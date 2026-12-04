using ClosedXML.Excel;
using Cobranza.Core.Formato;
using Cobranza.Datos.Servicios;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Cobranza.Escritorio.Infraestructura;

/// <summary>Exporta cualquier <see cref="Reporte"/> a Excel (.xlsx) o PDF.</summary>
public static class Exportador
{
    static Exportador() => QuestPDF.Settings.License = LicenseType.Community;

    public static void Excel(Reporte reporte, string empresa, string ruta)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add(NombreHoja(reporte.Titulo));

        hoja.Cell(1, 1).Value = empresa;
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(2, 1).Value = reporte.Titulo;
        hoja.Cell(2, 1).Style.Font.FontSize = 14;
        hoja.Cell(3, 1).Value = reporte.Subtitulo;

        const int filaTitulos = 5;
        for (var c = 0; c < reporte.Columnas.Count; c++)
        {
            var celda = hoja.Cell(filaTitulos, c + 1);
            celda.Value = reporte.Columnas[c].Titulo;
            celda.Style.Font.Bold = true;
            celda.Style.Fill.BackgroundColor = XLColor.FromHtml("#E6ECF2");
        }

        var fila = filaTitulos + 1;
        foreach (var datos in reporte.Filas.Append(reporte.Totales).OfType<object?[]>())
        {
            for (var c = 0; c < datos.Length; c++)
            {
                var celda = hoja.Cell(fila, c + 1);
                celda.Value = datos[c] switch
                {
                    null => Blank.Value,
                    long l => l,
                    int i => i,
                    var otro => otro.ToString(),
                };
                if (reporte.Columnas[c].EsMonto) celda.Style.NumberFormat.Format = "#,##0";
            }
            if (ReferenceEquals(datos, reporte.Totales)) hoja.Row(fila).Style.Font.Bold = true;
            fila++;
        }

        hoja.Columns().AdjustToContents();
        hoja.SheetView.FreezeRows(filaTitulos);
        libro.SaveAs(ruta);
    }

    public static void Pdf(Reporte reporte, string empresa, string ruta)
    {
        var horizontal = reporte.Columnas.Count > 6;
        Document.Create(doc => doc.Page(pagina =>
        {
            pagina.Size(horizontal ? PageSizes.A4.Landscape() : PageSizes.A4);
            pagina.Margin(28);
            pagina.DefaultTextStyle(t => t.FontSize(9).FontFamily("Segoe UI"));

            pagina.Header().PaddingBottom(10).Column(col =>
            {
                col.Item().Text(empresa).SemiBold().FontSize(11);
                col.Item().Text(reporte.Titulo).FontSize(15).SemiBold();
                col.Item().Text(reporte.Subtitulo).FontColor(Colors.Grey.Darken1);
            });

            pagina.Content().Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    foreach (var columna in reporte.Columnas) c.RelativeColumn((float)columna.Ancho);
                });

                tabla.Header(h =>
                {
                    foreach (var columna in reporte.Columnas)
                    {
                        var celda = h.Cell().Background("#E6ECF2").PaddingVertical(4).PaddingHorizontal(3);
                        (columna.EsMonto ? celda.AlignRight() : celda).Text(columna.Titulo).SemiBold();
                    }
                });

                foreach (var datos in reporte.Filas.Append(reporte.Totales).OfType<object?[]>())
                {
                    var esTotal = ReferenceEquals(datos, reporte.Totales);
                    for (var c = 0; c < datos.Length; c++)
                    {
                        var celda = tabla.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3).PaddingHorizontal(3);
                        var texto = (reporte.Columnas[c].EsMonto ? celda.AlignRight() : celda).Text(Formatear(datos[c], reporte.Columnas[c].EsMonto));
                        if (esTotal) texto.SemiBold();
                    }
                }
            });

            pagina.Footer().Row(r =>
            {
                r.RelativeItem().Text($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm}").FontColor(Colors.Grey.Darken1);
                r.RelativeItem().AlignRight().Text(t =>
                {
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            });
        })).GeneratePdf(ruta);
    }

    public static string Formatear(object? valor, bool esMonto) => valor switch
    {
        null => "",
        long l when esMonto => Moneda.Numero(l),
        _ => valor.ToString() ?? "",
    };

    private static string NombreHoja(string titulo)
    {
        var limpio = new string(titulo.Where(c => !"[]:*?/\\".Contains(c)).ToArray());
        return limpio.Length > 31 ? limpio[..31] : limpio;
    }
}
