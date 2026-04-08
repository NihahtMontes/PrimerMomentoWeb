using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

[Authorize(Roles = "Administrador")]
public class ProductosController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductosController(ApplicationDbContext context)
    {
        _context = context;
    }

    // 🔹 LISTA
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var items = await _context.CarritoItems
            .Include(c => c.Producto)
            .Where(c => c.UsuarioId == userId)
            .ToListAsync();

        return View(items); // ✅ ahora coincide
    }
    // 🔹 CREAR
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(Producto producto)
    {
        if (!ModelState.IsValid)
            return View(producto);

        _context.Add(producto);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // 🔹 EDITAR
    // GET: Edit
    public async Task<IActionResult> Edit(int id)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto == null) return NotFound();

        return View(producto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Producto producto)
    {
        if (id != producto.Id)
            return NotFound();

        if (!ModelState.IsValid)
            return View(producto);

        try
        {
            _context.Update(producto); // 🔥 CLAVE
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!_context.Productos.Any(e => e.Id == producto.Id))
                return NotFound();
            else
                throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // 🔹 ELIMINAR
    public async Task<IActionResult> Delete(int id)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto == null) return NotFound();

        return View(producto);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var producto = await _context.Productos.FindAsync(id);

        _context.Productos.Remove(producto);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // 🔹 DETALLE (opcional pero recomendado)
    public async Task<IActionResult> Details(int id)
    {
        var producto = await _context.Productos.FindAsync(id);
        if (producto == null) return NotFound();

        return View(producto);
    }
}