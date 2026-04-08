using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Authorize(Roles = "Administrador")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;

    public DashboardController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // 🔹 MÉTRICAS
        ViewBag.TotalProductos = await _context.Productos.CountAsync();
        ViewBag.TotalUsuarios = await _context.Users.CountAsync();
        ViewBag.TotalCotizaciones = await _context.Cotizaciones.CountAsync();

        // 🔹 AGRUPACIÓN POR MES
        var datos = await _context.Cotizaciones
            .GroupBy(c => c.Fecha.Month)
            .Select(g => new
            {
                Mes = g.Key,
                Cantidad = g.Count()
            })
            .ToListAsync();

        ViewBag.Meses = datos.Select(d => d.Mes).ToList();
        ViewBag.Cantidades = datos.Select(d => d.Cantidad).ToList();

        return View();
    }
}