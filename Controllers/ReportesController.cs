using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

[Authorize(Roles = "Administrador")]
public class ReportesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ReportesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> ProductosMasCotizados()
    {
        var datos = await _context.CotizacionDetalles
            .Include(d => d.Producto)
            .GroupBy(d => d.Producto.Nombre)
            .Select(g => new
            {
                Producto = g.Key,
                Total = g.Sum(x => x.Cantidad)
            })
            .OrderByDescending(x => x.Total)
            .ToListAsync();

        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(30);

                page.Header().Text("Reporte de Productos Más Cotizados")
                    .FontSize(20).Bold().AlignCenter();

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    // 🔥 HEADER (2 columnas = 2 celdas)
                    table.Header(header =>
                    {
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Producto").Bold();
                        header.Cell().Background(Colors.Grey.Lighten2).Padding(5).Text("Cantidad Total").Bold();
                    });

                    // 🔹 DATA
                    foreach (var item in datos)
                    {
                        table.Cell().Padding(5).Text(item.Producto);
                        table.Cell().Padding(5).Text(item.Total.ToString());
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text($"Generado: {DateTime.Now}");
            });
        });

        var stream = new MemoryStream();
        pdf.GeneratePdf(stream);

        return File(stream.ToArray(), "application/pdf", "ProductosMasCotizados.pdf");
    }
}