using Cobranza.Core.Reglas;

namespace Cobranza.Pruebas;

public class CopiasPruebas
{
    private static readonly DateTime Ahora = new(2026, 12, 4, 15, 0, 0);

    [Fact]
    public void Sin_copias_previas_corresponde_hacer_una() =>
        Assert.True(CopiasDeSeguridad.Corresponde(null, Ahora, CopiasDeSeguridad.Intervalo));

    [Theory]
    [InlineData(3, false)]   // hace 3 horas: todavía no
    [InlineData(4, true)]    // justo 4 horas
    [InlineData(30, true)]
    public void Corresponde_cada_4_horas(int horasAtras, bool esperado) =>
        Assert.Equal(esperado, CopiasDeSeguridad.Corresponde(Ahora.AddHours(-horasAtras), Ahora, CopiasDeSeguridad.Intervalo));

    [Fact]
    public void Nombre_del_archivo_lleva_base_y_fecha() =>
        Assert.Equal("Cobranza_2026-12-04_150000.bak", CopiasDeSeguridad.NombreArchivo("Cobranza", Ahora));

    [Fact]
    public void Borra_solo_las_viejas()
    {
        // Una copia por día durante 40 días; se guardan 30 días.
        var copias = Enumerable.Range(0, 40).Select(d => ($"c{d}", Ahora.AddDays(-d))).ToList();

        var borrar = CopiasDeSeguridad.ABorrar(copias, Ahora, 30);

        Assert.Equal(Enumerable.Range(31, 9).Select(d => $"c{d}"), borrar.OrderBy(r => int.Parse(r[1..])));
    }

    [Fact]
    public void Siempre_quedan_las_5_mas_nuevas_aunque_sean_viejas()
    {
        // El programa no se usó en meses: todas las copias son viejas.
        var copias = Enumerable.Range(0, 8).Select(d => ($"c{d}", Ahora.AddDays(-100 - d))).ToList();

        var borrar = CopiasDeSeguridad.ABorrar(copias, Ahora, 30);

        Assert.Equal(["c5", "c6", "c7"], borrar.OrderBy(r => r));
    }

    [Theory]
    [InlineData(500, "1 KB")]
    [InlineData(5_000_000, "4,8 MB")]
    public void Tamanio_legible(long bytes, string esperado) =>
        Assert.Equal(esperado, CopiasDeSeguridad.Tamanio(bytes).Replace('.', ','));
}
