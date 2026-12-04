namespace Cobranza.Core.Modelos;

/// <summary>
/// Una acción importante hecha en el sistema: quién, cuándo, desde qué PC y qué hizo.
/// Los registros solo se agregan; el programa nunca los modifica ni los borra.
/// </summary>
public class RegistroAuditoria
{
    public Guid Id { get; set; }
    public DateTime Fecha { get; set; }
    public Guid? UsuarioId { get; set; }
    /// <summary>Nombre del usuario en ese momento (o el nombre que se escribió, en un ingreso fallido).</summary>
    public string Usuario { get; set; } = "";
    /// <summary>Nombre de la PC desde donde se hizo.</summary>
    public string Equipo { get; set; } = "";
    public AccionAuditoria Accion { get; set; }
    public string Detalle { get; set; } = "";
    /// <summary>Cliente afectado, si corresponde (para ver la historia de un cliente).</summary>
    public Guid? ClienteId { get; set; }
}

public enum AccionAuditoria
{
    InicioSesion = 1,
    IngresoFallido,
    ClienteCreado,
    ClienteModificado,
    FacturaCreada,
    FacturaAnulada,
    PagoRegistrado,
    PagoAnulado,
    PromesaCreada,
    UsuarioCreado,
    UsuarioModificado,
    ClaveCambiada,
    ConfiguracionModificada,
    CopiaDeSeguridad,
    CopiaFallida,
}

public static class Acciones
{
    public static string Nombre(AccionAuditoria accion) => accion switch
    {
        AccionAuditoria.InicioSesion => "Inicio de sesión",
        AccionAuditoria.IngresoFallido => "Ingreso fallido",
        AccionAuditoria.ClienteCreado => "Cliente nuevo",
        AccionAuditoria.ClienteModificado => "Cliente modificado",
        AccionAuditoria.FacturaCreada => "Factura cargada",
        AccionAuditoria.FacturaAnulada => "Factura anulada",
        AccionAuditoria.PagoRegistrado => "Pago registrado",
        AccionAuditoria.PagoAnulado => "Pago anulado",
        AccionAuditoria.PromesaCreada => "Promesa de pago",
        AccionAuditoria.UsuarioCreado => "Usuario nuevo",
        AccionAuditoria.UsuarioModificado => "Usuario modificado",
        AccionAuditoria.ClaveCambiada => "Clave cambiada",
        AccionAuditoria.ConfiguracionModificada => "Configuración",
        AccionAuditoria.CopiaDeSeguridad => "Copia de seguridad",
        AccionAuditoria.CopiaFallida => "Copia fallida",
        _ => accion.ToString(),
    };

    /// <summary>Acciones que conviene mirar con atención (se resaltan en la pantalla).</summary>
    public static bool EsDelicada(AccionAuditoria accion) => accion is
        AccionAuditoria.IngresoFallido or AccionAuditoria.FacturaAnulada or AccionAuditoria.PagoAnulado or
        AccionAuditoria.UsuarioModificado or AccionAuditoria.ClaveCambiada or AccionAuditoria.CopiaFallida;
}
