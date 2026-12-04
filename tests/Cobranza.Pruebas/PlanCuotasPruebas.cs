using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;

namespace Cobranza.Pruebas;

public class PlanCuotasPruebas
{
    [Fact]
    public void Redondea_a_miles_y_la_diferencia_va_a_la_ultima_cuota()
    {
        var plan = PlanCuotas.Generar(1_000_000, 3, Frecuencia.Mensual, new DateOnly(2026, 1, 10));

        Assert.Equal([333_000, 333_000, 334_000], plan.Select(c => c.Monto));
        Assert.Equal(1_000_000, plan.Sum(c => c.Monto));
    }

    [Fact]
    public void Monto_exacto_no_cambia_la_ultima_cuota()
    {
        var plan = PlanCuotas.Generar(1_200_000, 12, Frecuencia.Mensual, new DateOnly(2026, 1, 10));

        Assert.All(plan, c => Assert.Equal(100_000, c.Monto));
    }

    [Theory]
    [InlineData(2_350_500, 7)]
    [InlineData(999_999, 4)]
    [InlineData(5_000_000, 18)]
    public void La_suma_de_las_cuotas_siempre_da_el_monto_financiado(long monto, int cantidad)
    {
        var plan = PlanCuotas.Generar(monto, cantidad, Frecuencia.Quincenal, new DateOnly(2026, 3, 1));

        Assert.Equal(cantidad, plan.Count);
        Assert.Equal(monto, plan.Sum(c => c.Monto));
        Assert.All(plan.SkipLast(1), c => Assert.Equal(0, c.Monto % 1000));
    }

    [Fact]
    public void Mes_corto_no_corre_el_dia_de_cobro()
    {
        var plan = PlanCuotas.Generar(400_000, 4, Frecuencia.Mensual, new DateOnly(2026, 1, 31));

        Assert.Equal(
            [new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 30)],
            plan.Select(c => c.Vencimiento));
    }

    [Fact]
    public void Semanal_suma_7_dias_y_quincenal_15()
    {
        var inicio = new DateOnly(2026, 12, 1);

        var semanal = PlanCuotas.Generar(300_000, 3, Frecuencia.Semanal, inicio);
        var quincenal = PlanCuotas.Generar(300_000, 3, Frecuencia.Quincenal, inicio);

        Assert.Equal([inicio, inicio.AddDays(7), inicio.AddDays(14)], semanal.Select(c => c.Vencimiento));
        Assert.Equal([inicio, inicio.AddDays(15), inicio.AddDays(30)], quincenal.Select(c => c.Vencimiento));
    }

    [Fact]
    public void Las_cuotas_se_numeran_desde_1()
    {
        var plan = PlanCuotas.Generar(500_000, 5, Frecuencia.Mensual, new DateOnly(2026, 1, 5));

        Assert.Equal([1, 2, 3, 4, 5], plan.Select(c => c.Numero));
    }

    [Fact]
    public void Montos_chicos_no_se_redondean_a_cero()
    {
        var plan = PlanCuotas.Generar(2_500, 5, Frecuencia.Semanal, new DateOnly(2026, 1, 5));

        Assert.Equal([500, 500, 500, 500, 500], plan.Select(c => c.Monto));
    }

    [Fact]
    public void Redondeo_configurable()
    {
        var plan = PlanCuotas.Generar(1_000_000, 3, Frecuencia.Mensual, new DateOnly(2026, 1, 10), redondeo: 10_000);

        Assert.Equal([330_000, 330_000, 340_000], plan.Select(c => c.Monto));
    }

    [Theory]
    [InlineData(0, 3)]
    [InlineData(-100, 3)]
    [InlineData(100_000, 0)]
    public void Datos_invalidos_dan_error(long monto, int cantidad)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PlanCuotas.Generar(monto, cantidad, Frecuencia.Mensual, new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void Primer_vencimiento_sugerido_es_un_periodo_despues_de_la_venta()
    {
        var venta = new DateOnly(2026, 1, 31);

        Assert.Equal(new DateOnly(2026, 2, 28), PlanCuotas.PrimerVencimientoSugerido(venta, Frecuencia.Mensual));
        Assert.Equal(new DateOnly(2026, 2, 15), PlanCuotas.PrimerVencimientoSugerido(venta, Frecuencia.Quincenal));
        Assert.Equal(new DateOnly(2026, 2, 7), PlanCuotas.PrimerVencimientoSugerido(venta, Frecuencia.Semanal));
    }
}
