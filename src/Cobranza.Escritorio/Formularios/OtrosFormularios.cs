using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.Formularios;

/// <summary>Promesa de pago: el cliente se compromete a pagar una cuota en una fecha.</summary>
public partial class PromesaFormViewModel(PromesasServicio promesas, ClientesServicio clientes, Sesion sesion) : FormularioBase
{
    public Guid ClienteId { get; set; }
    public Guid? CuotaInicial { get; set; }

    [ObservableProperty] public partial string Cliente { get; set; } = "";
    [ObservableProperty] public partial IReadOnlyList<CuotaParaPromesa> Cuotas { get; set; } = [];
    [ObservableProperty] public partial CuotaParaPromesa? Cuota { get; set; }
    [ObservableProperty] public partial DateTime? Fecha { get; set; } = DateTime.Today.AddDays(1);
    [ObservableProperty] public partial string MontoTexto { get; set; } = "";
    [ObservableProperty] public partial string Nota { get; set; } = "";

    public override async Task InicializarAsync()
    {
        var c = await clientes.ObtenerAsync(ClienteId) ?? throw new ErrorDeNegocio("El cliente no existe.");
        Cliente = $"{c.Apellido}, {c.Nombre}";
        Cuotas = await promesas.CuotasImpagasAsync(ClienteId);
        if (Cuotas.Count == 0) Error = "Este cliente no tiene cuotas pendientes.";
        Cuota = Cuotas.FirstOrDefault(q => q.CuotaId == CuotaInicial) ?? Cuotas.FirstOrDefault();
    }

    protected override async Task GuardarCoreAsync()
    {
        if (Cuota is null) throw new ErrorDeNegocio("Elija la cuota.");
        if (Fecha is null) throw new ErrorDeNegocio("Elija la fecha prometida.");
        long? monto = string.IsNullOrWhiteSpace(MontoTexto) ? null
            : Moneda.Parsear(MontoTexto) ?? throw new ErrorDeNegocio("El monto no es válido.");
        await promesas.CrearAsync(Cuota.CuotaId, DateOnly.FromDateTime(Fecha.Value), monto, Nota,
            sesion.UsuarioActual.NombreCompleto, DateOnly.FromDateTime(DateTime.Today));
    }
}

/// <summary>Buscador para elegir un cliente (por nombre, cédula, teléfono, barrio...).</summary>
public partial class ElegirClienteViewModel : FormularioBase
{
    private readonly ClientesServicio _clientes;
    private List<ClienteResumen> _todos = [];

    public ElegirClienteViewModel(ClientesServicio clientes)
    {
        _clientes = clientes;
        Lista = CollectionViewSource.GetDefaultView(Array.Empty<ClienteResumen>());
    }

    public string Titulo { get; set; } = "Elegir cliente";
    public Guid? Elegido => Seleccionado?.Id;

    [ObservableProperty] public partial ICollectionView Lista { get; set; }
    [ObservableProperty] public partial string Busqueda { get; set; } = "";
    [ObservableProperty] public partial ClienteResumen? Seleccionado { get; set; }

    partial void OnBusquedaChanged(string value)
    {
        Lista.Refresh();
        Seleccionado ??= Lista.Cast<ClienteResumen>().FirstOrDefault();
    }

    public override async Task InicializarAsync()
    {
        _todos = await _clientes.ListarAsync();
        Lista = CollectionViewSource.GetDefaultView(_todos);
        Lista.Filter = o => o is ClienteResumen c &&
                            Core.Reglas.Busqueda.Coincide(Busqueda, c.Nombre, c.Cedula, c.Telefono, c.Whatsapp, c.Barrio, c.Ciudad, c.Direccion);
    }

    protected override Task GuardarCoreAsync() =>
        Seleccionado is null ? throw new ErrorDeNegocio("Elija un cliente de la lista.") : Task.CompletedTask;
}

/// <summary>Alta o edición de un usuario del sistema.</summary>
public partial class UsuarioFormViewModel(UsuariosServicio usuarios) : FormularioBase
{
    private Guid? _id;

    public static IReadOnlyList<Opcion<Rol>> Roles { get; } =
        Enum.GetValues<Rol>().Select(r => new Opcion<Rol>(r, Permisos.Nombre(r))).ToList();

    public bool EsNuevo => _id is null;
    public string Titulo => EsNuevo ? "Nuevo usuario" : "Editar usuario";
    public string AyudaClave => EsNuevo ? "Clave (mínimo 6 caracteres)" : "Nueva clave (dejar vacío para no cambiarla)";

    [ObservableProperty] public partial string NombreCompleto { get; set; } = "";
    [ObservableProperty] public partial string NombreUsuario { get; set; } = "";
    [ObservableProperty] public partial Rol Rol { get; set; } = Rol.Cobrador;
    [ObservableProperty] public partial bool Activo { get; set; } = true;

    public string Clave { get; set; } = "";
    public string RepetirClave { get; set; } = "";

    public void Cargar(Usuario? u)
    {
        if (u is null) return;
        _id = u.Id;
        NombreCompleto = u.NombreCompleto;
        NombreUsuario = u.NombreUsuario;
        Rol = u.Rol;
        Activo = u.Activo;
    }

    protected override async Task GuardarCoreAsync()
    {
        if (Clave != RepetirClave) throw new ErrorDeNegocio("Las dos claves no coinciden.");
        if (_id is not { } id)
        {
            await usuarios.CrearAsync(NombreCompleto, NombreUsuario, Clave, Rol);
            return;
        }
        await usuarios.ActualizarAsync(id, NombreCompleto, Rol, Activo);
        if (Clave.Length > 0) await usuarios.CambiarClaveAsync(id, Clave);
    }
}
