namespace Cobranza.Core.Reglas;

/// <summary>Una cuota impaga con los datos que necesita la pantalla de cobros.</summary>
public sealed record CuotaPendiente(
    Guid CuotaId,
    Guid ClienteId,
    string Cliente,
    string Cedula,
    string Telefono,
    string Barrio,
    string Ciudad,
    string NumeroFactura,
    int NumeroCuota,
    int CantidadCuotas,
    long Saldo,
    DateOnly Vencimiento,
    DateOnly? FechaPromesa,
    long? MontoPromesa,
    Guid FacturaId = default);

public enum GrupoCobro
{
    Atrasado,
    Hoy,
    Manana,
    Proximos,
}

public sealed record LineaCobro(CuotaPendiente Cuota, int Dias, bool PorPromesa, bool PromesaIncumplida)
{
    /// <summary>Fecha en la que corresponde cobrar: la prometida si hay promesa vigente, si no el vencimiento.</summary>
    public DateOnly FechaCobro => PorPromesa ? Cuota.FechaPromesa!.Value : Cuota.Vencimiento;
}

public sealed record ClienteACobrar(
    Guid ClienteId,
    string Cliente,
    string Cedula,
    string Telefono,
    string Barrio,
    string Ciudad,
    GrupoCobro Grupo,
    int DiasMasUrgente,
    long Total,
    IReadOnlyList<LineaCobro> Lineas)
{
    public bool TienePromesaIncumplida => Lineas.Any(l => l.PromesaIncumplida);
    public bool TienePromesaVigente => Lineas.Any(l => l.PorPromesa);
}

public static class CobrosDelDia
{
    /// <summary>
    /// Agrupa por cliente las cuotas impagas que hay que cobrar desde hoy hasta
    /// <paramref name="diasAdelante"/> días, más todas las atrasadas. Si la cuota tiene una
    /// promesa de pago que todavía no venció, manda la fecha prometida. Cada cliente queda
    /// en el grupo de su cuota más urgente y la lista sale ordenada de más a menos urgente.
    /// </summary>
    public static IReadOnlyList<ClienteACobrar> Calcular(
        IEnumerable<CuotaPendiente> cuotas,
        DateOnly hoy,
        int diasAdelante)
    {
        var lineas = new List<LineaCobro>();
        foreach (var cuota in cuotas)
        {
            if (cuota.Saldo <= 0) continue;

            var diasVencimiento = cuota.Vencimiento.DayNumber - hoy.DayNumber;
            int? diasPromesa = cuota.FechaPromesa is { } promesa ? promesa.DayNumber - hoy.DayNumber : null;
            var porPromesa = diasPromesa >= 0;
            var promesaIncumplida = diasPromesa < 0;
            var dias = porPromesa ? diasPromesa!.Value : diasVencimiento;

            if (dias > diasAdelante) continue;
            lineas.Add(new LineaCobro(cuota, dias, porPromesa, promesaIncumplida));
        }

        return lineas
            .GroupBy(l => l.Cuota.ClienteId)
            .Select(g =>
            {
                var ordenadas = g.OrderBy(l => l.Dias).ThenBy(l => l.Cuota.NumeroCuota).ToList();
                var c = ordenadas[0].Cuota;
                var diasMasUrgente = ordenadas[0].Dias;
                return new ClienteACobrar(
                    c.ClienteId, c.Cliente, c.Cedula, c.Telefono, c.Barrio, c.Ciudad,
                    GrupoPorDias(diasMasUrgente),
                    diasMasUrgente,
                    ordenadas.Sum(l => l.Cuota.Saldo),
                    ordenadas);
            })
            .OrderBy(c => c.DiasMasUrgente)
            .ThenBy(c => c.Cliente, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static GrupoCobro GrupoPorDias(int dias) => dias switch
    {
        < 0 => GrupoCobro.Atrasado,
        0 => GrupoCobro.Hoy,
        1 => GrupoCobro.Manana,
        _ => GrupoCobro.Proximos,
    };

    /// <summary>Texto corto para la columna de días: "Vence hoy", "Atrasada 5 días"...</summary>
    public static string TextoDias(LineaCobro linea)
    {
        var verbo = linea.PorPromesa ? "Prometió pagar" : "Vence";
        return linea.Dias switch
        {
            0 => $"{verbo} hoy",
            1 => $"{verbo} mañana",
            > 1 => $"{verbo} en {linea.Dias} días",
            -1 => "Atrasada 1 día",
            _ => $"Atrasada {-linea.Dias} días",
        };
    }
}
