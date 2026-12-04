namespace Cobranza.Core.Reglas;

public enum SituacionCliente
{
    SinDeuda,
    AlDia,
    Atrasado,
    Moroso,
}

public enum EstadoCuota
{
    Pendiente,
    Vencida,
    Parcial,
    Pagada,
}

public static class Situacion
{
    /// <summary>Más de estos días de atraso = moroso.</summary>
    public const int DiasMoroso = 30;

    /// <summary>Se calcula siempre desde las cuotas: nunca se guarda como dato fijo.</summary>
    public static SituacionCliente DeCliente(long saldo, DateOnly? primerVencimientoImpago, DateOnly hoy)
    {
        if (saldo <= 0) return SituacionCliente.SinDeuda;
        var atraso = DiasAtraso(primerVencimientoImpago, hoy);
        return atraso switch
        {
            <= 0 => SituacionCliente.AlDia,
            <= DiasMoroso => SituacionCliente.Atrasado,
            _ => SituacionCliente.Moroso,
        };
    }

    /// <summary>Días desde el vencimiento impago más viejo (0 si no hay nada vencido).</summary>
    public static int DiasAtraso(DateOnly? primerVencimientoImpago, DateOnly hoy) =>
        primerVencimientoImpago is { } v && v < hoy ? hoy.DayNumber - v.DayNumber : 0;

    public static EstadoCuota DeCuota(long monto, long pagado, DateOnly vencimiento, DateOnly hoy) =>
        pagado >= monto ? EstadoCuota.Pagada
        : vencimiento < hoy ? EstadoCuota.Vencida
        : pagado > 0 ? EstadoCuota.Parcial
        : EstadoCuota.Pendiente;

    /// <summary>Tramo de antigüedad de la deuda para el reporte: 0 = no vencido, 1 = 1–30 días, 2 = 31–60, 3 = 61–90, 4 = más de 90.</summary>
    public static int TramoAtraso(int diasAtraso) => diasAtraso switch
    {
        <= 0 => 0,
        <= 30 => 1,
        <= 60 => 2,
        <= 90 => 3,
        _ => 4,
    };

    public static string Nombre(SituacionCliente s) => s switch
    {
        SituacionCliente.SinDeuda => "Sin deuda",
        SituacionCliente.AlDia => "Al día",
        SituacionCliente.Atrasado => "Atrasado",
        _ => "Moroso",
    };

    public static string Nombre(EstadoCuota e) => e switch
    {
        EstadoCuota.Pagada => "Pagada",
        EstadoCuota.Vencida => "Vencida",
        EstadoCuota.Parcial => "Pago parcial",
        _ => "Pendiente",
    };
}
