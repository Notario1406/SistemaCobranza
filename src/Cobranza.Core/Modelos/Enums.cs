namespace Cobranza.Core.Modelos;

public enum Rol
{
    Administrador = 1,
    Supervisor = 2,
    Cobrador = 3,
    Caja = 4,
    SoloLectura = 5,
}

public enum Frecuencia
{
    Semanal = 1,
    /// <summary>Cada 15 días.</summary>
    Quincenal = 2,
    Mensual = 3,
}

public enum EstadoCliente
{
    Activo = 1,
    Suspendido = 2,
    Inactivo = 3,
}

public enum MetodoPago
{
    Efectivo = 1,
    Transferencia = 2,
    Tarjeta = 3,
    Giro = 4,
}
