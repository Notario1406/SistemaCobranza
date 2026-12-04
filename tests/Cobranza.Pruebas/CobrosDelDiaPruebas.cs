using Cobranza.Core.Reglas;

namespace Cobranza.Pruebas;

public class CobrosDelDiaPruebas
{
    private static readonly DateOnly Hoy = new(2026, 12, 4);

    private static CuotaPendiente Cuota(
        Guid cliente, int diasHastaVencimiento, long saldo = 100_000, int numero = 1,
        int? diasHastaPromesa = null, string nombre = "Pérez, Ana") =>
        new(Guid.NewGuid(), cliente, nombre, "1.234.567", "0981 111 222", "Centro", "Ciudad",
            "001-001-0000001", numero, 10, saldo, Hoy.AddDays(diasHastaVencimiento),
            diasHastaPromesa is { } d ? Hoy.AddDays(d) : null, null);

    [Fact]
    public void Agrupa_por_cliente_y_suma_el_total()
    {
        var ana = Guid.NewGuid();
        var cuotas = new[] { Cuota(ana, -10, 100_000, 1), Cuota(ana, 0, 150_000, 2) };

        var resultado = CobrosDelDia.Calcular(cuotas, Hoy, 7);

        var cliente = Assert.Single(resultado);
        Assert.Equal(250_000, cliente.Total);
        Assert.Equal(2, cliente.Lineas.Count);
    }

    [Fact]
    public void El_cliente_va_al_grupo_de_su_cuota_mas_urgente()
    {
        var ana = Guid.NewGuid();
        var resultado = CobrosDelDia.Calcular([Cuota(ana, 0), Cuota(ana, -3)], Hoy, 7);

        Assert.Equal(GrupoCobro.Atrasado, resultado[0].Grupo);
        Assert.Equal(-3, resultado[0].DiasMasUrgente);
    }

    [Theory]
    [InlineData(-1, GrupoCobro.Atrasado)]
    [InlineData(0, GrupoCobro.Hoy)]
    [InlineData(1, GrupoCobro.Manana)]
    [InlineData(5, GrupoCobro.Proximos)]
    public void Grupo_segun_los_dias(int dias, GrupoCobro esperado)
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), dias)], Hoy, 7);

        Assert.Equal(esperado, resultado[0].Grupo);
    }

    [Fact]
    public void No_incluye_cuotas_que_vencen_despues_del_rango()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), 8)], Hoy, 7);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Siempre_incluye_las_atrasadas_aunque_sean_muy_viejas()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), -400)], Hoy, 3);

        Assert.Single(resultado);
    }

    [Fact]
    public void Ignora_cuotas_sin_saldo()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), 0, saldo: 0)], Hoy, 7);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Promesa_vigente_manda_la_fecha_prometida()
    {
        // Cuota atrasada 10 días, pero prometió pagar en 2 días.
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), -10, diasHastaPromesa: 2)], Hoy, 7);

        var linea = resultado[0].Lineas[0];
        Assert.True(linea.PorPromesa);
        Assert.False(linea.PromesaIncumplida);
        Assert.Equal(2, linea.Dias);
        Assert.Equal(Hoy.AddDays(2), linea.FechaCobro);
        Assert.Equal(GrupoCobro.Proximos, resultado[0].Grupo);
    }

    [Fact]
    public void Promesa_para_hoy_todavia_no_esta_incumplida()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), -10, diasHastaPromesa: 0)], Hoy, 7);

        Assert.True(resultado[0].Lineas[0].PorPromesa);
        Assert.Equal(GrupoCobro.Hoy, resultado[0].Grupo);
    }

    [Fact]
    public void Promesa_vencida_sin_pago_queda_incumplida_y_vuelve_al_vencimiento()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), -10, diasHastaPromesa: -1)], Hoy, 7);

        var linea = resultado[0].Lineas[0];
        Assert.False(linea.PorPromesa);
        Assert.True(linea.PromesaIncumplida);
        Assert.Equal(-10, linea.Dias);
        Assert.True(resultado[0].TienePromesaIncumplida);
    }

    [Fact]
    public void Promesa_lejana_saca_la_cuota_del_rango()
    {
        var resultado = CobrosDelDia.Calcular([Cuota(Guid.NewGuid(), -10, diasHastaPromesa: 20)], Hoy, 7);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Ordena_de_mas_urgente_a_menos_urgente()
    {
        var cuotas = new[]
        {
            Cuota(Guid.NewGuid(), 3, nombre: "C"),
            Cuota(Guid.NewGuid(), -5, nombre: "A"),
            Cuota(Guid.NewGuid(), 0, nombre: "B"),
        };

        var resultado = CobrosDelDia.Calcular(cuotas, Hoy, 7);

        Assert.Equal(["A", "B", "C"], resultado.Select(c => c.Cliente));
    }

    [Theory]
    [InlineData(0, false, "Vence hoy")]
    [InlineData(1, false, "Vence mañana")]
    [InlineData(4, false, "Vence en 4 días")]
    [InlineData(-1, false, "Atrasada 1 día")]
    [InlineData(-6, false, "Atrasada 6 días")]
    [InlineData(0, true, "Prometió pagar hoy")]
    public void Texto_de_dias(int dias, bool porPromesa, string esperado)
    {
        var linea = new LineaCobro(Cuota(Guid.NewGuid(), dias), dias, porPromesa, false);

        Assert.Equal(esperado, CobrosDelDia.TextoDias(linea));
    }
}
