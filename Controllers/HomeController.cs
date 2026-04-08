using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrimerMomento.Models;
using System.Diagnostics;

namespace PrimerMomento.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        // ?? INYECCIÓN DEL CONTEXTO
        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // ?? Si es admin ? dashboard
            if (User.IsInRole("Administrador"))
                return RedirectToAction("Index", "Dashboard");

            // ?? Mostrar productos
            var productos = await _context.Productos.ToListAsync();
            return View(productos);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}