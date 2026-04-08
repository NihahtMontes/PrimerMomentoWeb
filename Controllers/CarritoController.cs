using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[Authorize(Roles = "Cliente")]
public class CarritoController : Controller
{
    private readonly ApplicationDbContext _context;

    public CarritoController(ApplicationDbContext context)
    {
        _context = context;
    }

    // 🔹 VER CARRITO
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var items = await _context.CarritoItems
            .Include(c => c.Producto)
            .Where(c => c.UsuarioId == userId)
            .ToListAsync();

        return View(items); // 🔥 LISTA, NO CARRITO
    }

    // 🔹 AGREGAR PRODUCTO
    public async Task<IActionResult> Agregar(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var producto = await _context.Productos.FindAsync(id);
        if (producto == null) return NotFound();

        var item = await _context.CarritoItems
            .FirstOrDefaultAsync(x => x.ProductoId == id && x.UsuarioId == userId);

        if (item != null)
        {
            if (item.Cantidad + 1 > producto.Stock)
            {
                TempData["Error"] = "No hay suficiente stock";
                return RedirectToAction("Index", "Home");
            }

            item.Cantidad++;
        }
        else
        {
            item = new CarritoItem
            {
                ProductoId = id,
                UsuarioId = userId,
                Cantidad = 1
            };

            _context.CarritoItems.Add(item);
        }

        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // 🔹 ACTUALIZAR
    [HttpPost]
    public async Task<IActionResult> Actualizar(int itemId, int cantidad)
    {
        var item = await _context.CarritoItems
            .Include(i => i.Producto)
            .FirstOrDefaultAsync(i => i.Id == itemId);

        if (item == null) return NotFound();

        if (cantidad > item.Producto.Stock)
        {
            TempData["Error"] = "Stock insuficiente";
            return RedirectToAction("Index");
        }

        item.Cantidad = cantidad;

        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    // 🔹 ELIMINAR
    public async Task<IActionResult> Eliminar(int id)
    {
        var item = await _context.CarritoItems.FindAsync(id);

        if (item != null)
        {
            _context.CarritoItems.Remove(item);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("Index");
    }

    // 🔥 FINALIZAR
    public async Task<IActionResult> Finalizar()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var items = await _context.CarritoItems
            .Include(i => i.Producto)
            .Where(i => i.UsuarioId == userId)
            .ToListAsync();

        var cotizacion = new Cotizacion
        {
            UsuarioId = userId,
            Fecha = DateTime.Now,
            Detalles = new List<CotizacionDetalle>()
        };

        string mensaje = "Hola, quiero cotizar:%0A";

        foreach (var item in items)
        {
            cotizacion.Detalles.Add(new CotizacionDetalle
            {
                ProductoId = item.ProductoId,
                Cantidad = item.Cantidad,
                PrecioUnitario = item.Producto.Precio
            });

            mensaje += $"- {item.Producto.Nombre} x{item.Cantidad}%0A";
        }

        _context.Cotizaciones.Add(cotizacion);

        // 🔥 LIMPIAR CARRITO
        _context.CarritoItems.RemoveRange(items);

        await _context.SaveChangesAsync();

        var url = "https://wa.me/59163916139?text=" + mensaje;

        return Redirect(url);
    }
}