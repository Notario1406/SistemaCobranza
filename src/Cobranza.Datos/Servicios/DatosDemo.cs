using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace Cobranza.Datos.Servicios;

/// <summary>
/// Llena la base de demostración (CobranzaDemo) con datos inventados, para mostrar el sistema
/// y sacar capturas sin usar datos reales. Nunca se usa en la base real.
/// </summary>
public static class DatosDemo
{
    public const string UsuarioDemo = "admin";
    public const string ClaveDemo = "admin123";

    private static readonly string[] Nombres =
    [
        "María", "José", "Juan", "Ana", "Carlos", "Rosa", "Luis", "Lucía", "Pedro", "Andrea", "Miguel", "Sofía",
        "Jorge", "Liz", "Ramón", "Gabriela", "Fernando", "Natalia", "Víctor", "Fátima", "Derlis", "Mirian",
        "Hugo", "Celeste", "Óscar", "Patricia", "Ricardo", "Belén", "Diego", "Noelia", "Fabio", "Romina",
    ];

    private static readonly string[] Apellidos =
    [
        "González", "Benítez", "Martínez", "López", "Giménez", "Vera", "Duarte", "Ramírez", "Acosta", "Rojas",
        "Báez", "Ortiz", "Cáceres", "Villalba", "Fernández", "Cabrera", "Ayala", "Aquino", "Espínola", "Franco",
        "Insfrán", "Ruiz Díaz", "Sanabria", "Galeano", "Núñez", "Morínigo", "Sosa", "Paredes", "Brítez", "Riveros",
    ];

    private static readonly string[] Barrios =
    [
        "San Pedro", "Centro", "San Isidro", "Santa Rosa", "Villa Morra", "San Antonio", "Las Mercedes",
        "Itá Ybaté", "San Blas", "Bernardino Caballero", "Santa María", "Pacu Cuá", "San Roque", "Fátima",
    ];

    private static readonly string[] Ciudades = ["Ciudad del Este", "Hernandarias", "Minga Guazú", "Presidente Franco"];

    private static readonly string[] Calles =
    [
        "Mcal. López", "Avda. San Blas", "Tte. Fariña", "Calle 1", "Itapúa", "Cerro Corá", "Boquerón",
        "Gral. Díaz", "Pa'i Pérez", "Carlos A. López", "Avda. Paraná", "Curupayty",
    ];

    public static async Task CargarSiEstaVaciaAsync(CobranzaDbContext db, DateOnly hoy, CancellationToken ct = default)
    {
        if (await db.Usuarios.AnyAsync(ct)) return;

        var r = new Random(2026);
        var ahora = DateTime.Now;

        var empresa = await db.Empresa.FirstAsync(ct);
        empresa.Nombre = "Comercial Demo";
        empresa.Ruc = "80000000-0";
        empresa.Telefono = "0981 000 000";

        var admin = new Usuario
        {
            NombreUsuario = UsuarioDemo, NombreCompleto = "Administrador Demo", ClaveHash = ClaveHasher.Hashear(ClaveDemo),
            Rol = Rol.Administrador, CreadoEn = ahora,
        };
        var cobrador = new Usuario
        {
            NombreUsuario = "cobrador", NombreCompleto = "Cobrador Demo", ClaveHash = ClaveHasher.Hashear("cobrador123"),
            Rol = Rol.Cobrador, CreadoEn = ahora,
        };
        db.Usuarios.AddRange(admin, cobrador);

        var cedulas = new HashSet<string>();
        var nroFactura = 1200;
        var nroRecibo = 5000;

        for (var i = 0; i < 90; i++)
        {
            string cedula;
            do cedula = r.Next(1_200_000, 6_900_000).ToString("N0", new System.Globalization.CultureInfo("es-ES"));
            while (!cedulas.Add(cedula));

            var cliente = new Cliente
            {
                Nombre = Nombres[r.Next(Nombres.Length)],
                Apellido = $"{Apellidos[r.Next(Apellidos.Length)]} {Apellidos[r.Next(Apellidos.Length)]}",
                Cedula = cedula,
                Telefono = $"09{r.Next(71, 86)} {r.Next(100, 999)} {r.Next(100, 999)}",
                Direccion = $"{Calles[r.Next(Calles.Length)]} c/ {Calles[r.Next(Calles.Length)]}",
                Barrio = Barrios[r.Next(Barrios.Length)],
                Ciudad = Ciudades[r.Next(Ciudades.Length)],
                FechaAlta = ahora.AddDays(-r.Next(30, 400)),
                CobradorId = cobrador.Id,
                Cobrador = cobrador,
            };
            cliente.Whatsapp = cliente.Telefono;
            db.Clientes.Add(cliente);

            // Perfil de pago: 60 % al día, 25 % atrasado, 15 % moroso.
            var perfil = r.NextDouble();
            var cantidadFacturas = r.NextDouble() < 0.25 ? 2 : 1;

            for (var f = 0; f < cantidadFacturas; f++)
            {
                var frecuencia = r.NextDouble() switch { < 0.6 => Frecuencia.Mensual, < 0.85 => Frecuencia.Quincenal, _ => Frecuencia.Semanal };
                var cantidad = frecuencia switch
                {
                    Frecuencia.Mensual => r.Next(6, 19),
                    Frecuencia.Quincenal => r.Next(6, 25),
                    _ => r.Next(8, 31),
                };
                // A una parte de las facturas se le hace caer una cuota justo hoy, para que la demo tenga cobros del día.
                var periodos = r.Next(1, 6);
                var fechaVenta = r.NextDouble() < 0.2
                    ? frecuencia switch
                    {
                        Frecuencia.Mensual => hoy.AddMonths(-periodos),
                        Frecuencia.Quincenal => hoy.AddDays(-15 * periodos),
                        _ => hoy.AddDays(-7 * periodos),
                    }
                    : hoy.AddDays(-r.Next(5, 320));
                var total = r.Next(80, 800) * 10_000L;
                var entrega = r.NextDouble() < 0.4 ? total / 10 / 10_000 * 10_000 : 0;

                var factura = new Factura
                {
                    Cliente = cliente,
                    Numero = $"001-001-{nroFactura++:0000000}",
                    Fecha = fechaVenta,
                    MontoTotal = total,
                    EntregaInicial = entrega,
                    Frecuencia = frecuencia,
                    CantidadCuotas = cantidad,
                    CreadaEn = fechaVenta.ToDateTime(new TimeOnly(9, 0)),
                    CreadaPor = admin.NombreCompleto,
                };
                db.Facturas.Add(factura); // al agregarla EF le asigna el Id, que usan los pagos

                var plan = PlanCuotas.Generar(factura.MontoFinanciado, cantidad, frecuencia,
                    PlanCuotas.PrimerVencimientoSugerido(fechaVenta, frecuencia));

                var vencidas = plan.Count(c => c.Vencimiento < hoy);
                var impagas = perfil switch
                {
                    < 0.60 => 0,
                    < 0.85 => r.Next(1, 3),
                    _ => r.Next(3, 7),
                };
                var pagadasHasta = Math.Max(0, vencidas - impagas); // cuotas 1..pagadasHasta quedan pagadas

                foreach (var p in plan)
                {
                    var cuota = new Cuota { Factura = factura, Numero = p.Numero, Monto = p.Monto, Vencimiento = p.Vencimiento };
                    factura.Cuotas.Add(cuota);

                    long pagado = p.Numero <= pagadasHasta ? p.Monto
                        : p.Numero == pagadasHasta + 1 && impagas > 0 && r.NextDouble() < 0.3 ? p.Monto / 2 / 1000 * 1000
                        : 0;
                    if (pagado == 0) continue;

                    cuota.MontoPagado = pagado;
                    var diaPago = p.Vencimiento.AddDays(r.Next(-3, 4));
                    if (diaPago > hoy) diaPago = hoy;
                    // Varias cuotas recién vencidas se cobran hoy, para que el cierre de caja de la demo tenga movimientos.
                    if (p.Vencimiento >= hoy.AddDays(-6) && r.NextDouble() < 0.6) diaPago = hoy;
                    db.Pagos.Add(new Pago
                    {
                        ClienteId = cliente.Id, FacturaId = factura.Id,
                        Aplicaciones = [new PagoCuota { Cuota = cuota, Monto = pagado }],
                        Fecha = diaPago.ToDateTime(new TimeOnly(r.Next(8, 18), r.Next(0, 60))),
                        Monto = pagado,
                        Metodo = r.NextDouble() < 0.85 ? MetodoPago.Efectivo : MetodoPago.Transferencia,
                        UsuarioId = cobrador.Id,
                        Usuario = cobrador.NombreCompleto,
                    });
                }

                // Algunos atrasados prometieron pagar.
                var primeraImpaga = factura.Cuotas.FirstOrDefault(c => c.MontoPagado < c.Monto && c.Vencimiento < hoy);
                if (primeraImpaga is not null && r.NextDouble() < 0.35)
                {
                    db.Promesas.Add(new Promesa
                    {
                        Cuota = primeraImpaga,
                        FechaPrometida = hoy.AddDays(r.Next(-4, 6)),
                        MontoPrometido = primeraImpaga.Saldo,
                        Nota = "Dijo que cobra a fin de semana.",
                        CreadaEn = ahora.AddDays(-r.Next(1, 6)),
                        CreadaPor = cobrador.NombreCompleto,
                    });
                }
            }
        }

        // Los recibos del talonario se numeran en orden de fecha, como en la realidad.
        foreach (var pago in db.ChangeTracker.Entries<Pago>().Select(e => e.Entity).OrderBy(p => p.Fecha))
            pago.NumeroRecibo = (nroRecibo++).ToString();

        await db.SaveChangesAsync(ct);
    }
}
