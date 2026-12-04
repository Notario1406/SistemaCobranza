using Cobranza.Core.Formato;
using Cobranza.Core.Reglas;

namespace Cobranza.Pruebas;

public class BusquedaPruebas
{
    private static readonly string[] Cliente = ["Giménez Núñez, Juan", "2.935.707", "0978 713 334", "San Pedro", "Minga Guazú"];

    [Theory]
    [InlineData("juan")]
    [InlineData("JUAN GIMENEZ")]            // otro orden, mayúsculas, sin tilde
    [InlineData("nunez")]
    [InlineData("2935707")]                 // cédula sin puntos
    [InlineData("2.935.707")]               // cédula con puntos
    [InlineData("935707")]                  // parte de la cédula
    [InlineData("0978713334")]              // teléfono sin espacios
    [InlineData("0978 713 334")]            // teléfono con espacios
    [InlineData("0978-713")]                // teléfono con guion
    [InlineData("minga")]
    [InlineData("san pedro juan")]
    [InlineData("")]
    public void Encuentra(string consulta) => Assert.True(Busqueda.Coincide(consulta, Cliente));

    [Theory]
    [InlineData("pedro gonzalez")]          // "gonzalez" no está
    [InlineData("1234567")]
    [InlineData("juana")]
    public void No_encuentra(string consulta) => Assert.False(Busqueda.Coincide(consulta, Cliente));

    [Fact]
    public void Los_digitos_no_se_mezclan_entre_campos()
    {
        // "707" está al final de la C.I. y "0978" al principio del teléfono: juntos "7070978" no existen.
        Assert.False(Busqueda.Coincide("7070978", Cliente));
    }
}

public class AplicacionPagosPruebas
{
    private static readonly Guid C1 = Guid.NewGuid(), C2 = Guid.NewGuid(), C3 = Guid.NewGuid();
    private static readonly CuotaConSaldo[] Cuotas = [new(C1, 1, 100_000), new(C2, 2, 100_000), new(C3, 3, 100_000)];

    [Fact]
    public void Pago_exacto_de_una_cuota()
    {
        var r = AplicacionPagos.Distribuir(Cuotas, 100_000);

        Assert.Equal([new AplicacionCuota(C1, 1, 100_000)], r);
    }

    [Fact]
    public void Pago_de_dos_cuotas_y_media()
    {
        var r = AplicacionPagos.Distribuir(Cuotas, 250_000);

        Assert.Equal([new(C1, 1, 100_000), new(C2, 2, 100_000), new AplicacionCuota(C3, 3, 50_000)], r);
    }

    [Fact]
    public void Empieza_por_la_cuota_mas_vieja_aunque_vengan_desordenadas()
    {
        var r = AplicacionPagos.Distribuir(Cuotas.Reverse(), 50_000);

        Assert.Equal(1, r.Single().Numero);
    }

    [Fact]
    public void Saltea_cuotas_ya_pagadas()
    {
        var r = AplicacionPagos.Distribuir([new(C1, 1, 0), new(C2, 2, 30_000), new(C3, 3, 100_000)], 50_000);

        Assert.Equal([new(C2, 2, 30_000), new AplicacionCuota(C3, 3, 20_000)], r);
    }

    [Fact]
    public void No_permite_cobrar_mas_de_lo_que_se_debe()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => AplicacionPagos.Distribuir(Cuotas, 300_001));
        Assert.Contains("300.000", ex.Message);
    }

    [Fact]
    public void Monto_cero_es_invalido() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AplicacionPagos.Distribuir(Cuotas, 0));
}

public class RecibosPruebas
{
    [Fact]
    public void Detecta_recibos_que_faltan() =>
        Assert.Equal([103L, 105L, 106L], Recibos.Huecos(["101", "102", "104", "107"]));

    [Fact]
    public void Sin_huecos_si_son_correlativos() =>
        Assert.Empty(Recibos.Huecos(["5", "3", "4"]));

    [Fact]
    public void Ignora_recibos_no_numericos_y_vacios() =>
        Assert.Equal([2L], Recibos.Huecos(["1", "A-15", null, " ", "3"]));

    [Fact]
    public void Con_uno_o_ninguno_no_hay_huecos()
    {
        Assert.Empty(Recibos.Huecos([]));
        Assert.Empty(Recibos.Huecos(["10"]));
    }
}

public class SituacionPruebas
{
    private static readonly DateOnly Hoy = new(2026, 12, 4);

    [Theory]
    [InlineData(0, null, SituacionCliente.SinDeuda)]
    [InlineData(100_000, 5, SituacionCliente.AlDia)]        // la primera impaga vence en 5 días
    [InlineData(100_000, 0, SituacionCliente.AlDia)]        // vence hoy: todavía no está atrasado
    [InlineData(100_000, -1, SituacionCliente.Atrasado)]
    [InlineData(100_000, -30, SituacionCliente.Atrasado)]
    [InlineData(100_000, -31, SituacionCliente.Moroso)]
    public void Situacion_del_cliente(long saldo, int? diasVencimiento, SituacionCliente esperada)
    {
        DateOnly? venc = diasVencimiento is { } d ? Hoy.AddDays(d) : null;
        Assert.Equal(esperada, Situacion.DeCliente(saldo, venc, Hoy));
    }

    [Theory]
    [InlineData(100, 100, 0, EstadoCuota.Pagada)]
    [InlineData(100, 100, -10, EstadoCuota.Pagada)]
    [InlineData(100, 0, -1, EstadoCuota.Vencida)]
    [InlineData(100, 50, -1, EstadoCuota.Vencida)]
    [InlineData(100, 50, 3, EstadoCuota.Parcial)]
    [InlineData(100, 0, 0, EstadoCuota.Pendiente)]
    public void Estado_de_la_cuota(long monto, long pagado, int dias, EstadoCuota esperado) =>
        Assert.Equal(esperado, Situacion.DeCuota(monto, pagado, Hoy.AddDays(dias), Hoy));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(30, 1)]
    [InlineData(31, 2)]
    [InlineData(90, 3)]
    [InlineData(91, 4)]
    public void Tramos_de_atraso(int dias, int tramo) => Assert.Equal(tramo, Situacion.TramoAtraso(dias));
}

public class ParsearMontoPruebas
{
    [Theory]
    [InlineData("1.250.000", 1_250_000L)]
    [InlineData("1250000", 1_250_000L)]
    [InlineData("Gs. 1.250.000", 1_250_000L)]
    [InlineData(" 500 ", 500L)]
    [InlineData("", null)]
    [InlineData("abc", null)]
    [InlineData("-500", null)]
    [InlineData("12,5", null)]
    public void Parsea(string texto, long? esperado) => Assert.Equal(esperado, Moneda.Parsear(texto));
}
