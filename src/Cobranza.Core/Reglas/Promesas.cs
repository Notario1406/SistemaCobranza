namespace Cobranza.Core.Reglas;

public enum EstadoPromesa
{
    Pendiente,
    Cumplida,
    Incumplida,
}

public static class Promesas
{
    /// <summary>
    /// El estado de una promesa nunca se marca a mano: se cumple cuando la cuota queda pagada
    /// y se incumple cuando pasa la fecha prometida sin que se pague.
    /// </summary>
    public static EstadoPromesa Estado(DateOnly fechaPrometida, bool cuotaPagada, DateOnly hoy)
    {
        if (cuotaPagada) return EstadoPromesa.Cumplida;
        return fechaPrometida < hoy ? EstadoPromesa.Incumplida : EstadoPromesa.Pendiente;
    }
}
