using CommunityToolkit.Mvvm.ComponentModel;
using Cobranza.Core.Modelos;
using Cobranza.Datos.Servicios;
using Cobranza.Escritorio.Infraestructura;

namespace Cobranza.Escritorio.Formularios;

public partial class ClienteFormViewModel(ClientesServicio clientes) : FormularioBase
{
    public Guid? ClienteId { get; set; }
    public Guid? IdGuardado { get; private set; }

    public string Titulo => ClienteId is null ? "Nuevo cliente" : "Editar cliente";

    public static IReadOnlyList<Opcion<EstadoCliente>> Estados { get; } =
    [
        new(EstadoCliente.Activo, "Activo"),
        new(EstadoCliente.Suspendido, "Suspendido (no se le vende más a crédito)"),
        new(EstadoCliente.Inactivo, "Inactivo"),
    ];

    [ObservableProperty] public partial string Nombre { get; set; } = "";
    [ObservableProperty] public partial string Apellido { get; set; } = "";
    [ObservableProperty] public partial string Cedula { get; set; } = "";
    [ObservableProperty] public partial string Telefono { get; set; } = "";
    [ObservableProperty] public partial string Whatsapp { get; set; } = "";
    [ObservableProperty] public partial string Direccion { get; set; } = "";
    [ObservableProperty] public partial string Barrio { get; set; } = "";
    [ObservableProperty] public partial string Ciudad { get; set; } = "";
    [ObservableProperty] public partial string Referencia { get; set; } = "";
    [ObservableProperty] public partial string LugarTrabajo { get; set; } = "";
    [ObservableProperty] public partial string TelefonoLaboral { get; set; } = "";
    [ObservableProperty] public partial string UbicacionUrl { get; set; } = "";
    [ObservableProperty] public partial EstadoCliente Estado { get; set; } = EstadoCliente.Activo;

    public override async Task InicializarAsync()
    {
        if (ClienteId is not { } id) return;
        var c = await clientes.ObtenerAsync(id) ?? throw new ErrorDeNegocio("El cliente ya no existe.");
        Nombre = c.Nombre;
        Apellido = c.Apellido;
        Cedula = c.Cedula;
        Telefono = c.Telefono;
        Whatsapp = c.Whatsapp ?? "";
        Direccion = c.Direccion;
        Barrio = c.Barrio;
        Ciudad = c.Ciudad;
        Referencia = c.Referencia ?? "";
        LugarTrabajo = c.LugarTrabajo ?? "";
        TelefonoLaboral = c.TelefonoLaboral ?? "";
        UbicacionUrl = c.UbicacionUrl ?? "";
        Estado = c.Estado;
    }

    protected override async Task GuardarCoreAsync()
    {
        IdGuardado = await clientes.GuardarAsync(new Cliente
        {
            Id = ClienteId ?? Guid.Empty,
            Nombre = Nombre, Apellido = Apellido, Cedula = Cedula, Telefono = Telefono, Whatsapp = Whatsapp,
            Direccion = Direccion, Barrio = Barrio, Ciudad = Ciudad, Referencia = Referencia, LugarTrabajo = LugarTrabajo,
            TelefonoLaboral = TelefonoLaboral, UbicacionUrl = UbicacionUrl, Estado = Estado,
        });
    }
}
