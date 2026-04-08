# 🏨 Guía Completa: Sistema Web de Reservas de Hoteles en ASP.NET Core MVC

> **Propósito de este documento:** Guía definitiva para construir este proyecto desde cero, incluyendo el orden correcto, errores conocidos y cómo evitarlos. Está pensada para ser usada junto con las instrucciones del docente por cualquier IA (ChatGPT, Gemini, etc.) como contexto de referencia.

---

## 📌 Instrucciones Base del Docente

Cuando uses este documento con una IA, pega también las instrucciones del docente. El sistema que debes construir comprende:

- **ASP.NET Core MVC** con Entity Framework Core
- **Identity** para autenticación y roles (`Administrador`, `Cliente`)
- **CRUD de Hoteles** (solo Administrador)
- **Reservas** (Clientes logueados)
- **Dashboard** con métricas y gráficos (solo Administrador)
- **Reportes en PDF** con QuestPDF (solo Administrador)
- **Bootstrap 5** para la interfaz
- **Validaciones** con Data Annotations

---

## 🗂️ Orden Correcto de Construcción

Siempre seguir este orden estricto. Si se salta algún paso, los siguientes pueden fallar.

```
1. Crear proyecto MVC base (sin autenticación)
2. Instalar paquetes NuGet
3. Crear modelos (Hotel, Reserva, ApplicationUser)
4. Crear ApplicationDbContext
5. Configurar Program.cs (DbContext + Identity + Cookie)
6. Actualizar appsettings.json (cadena de conexión)
7. Crear DbSeeder (roles + usuarios default)
8. Agregar llamada al Seeder en Program.cs
9. Add-Migration + Update-Database
10. Scaffolding de Controllers con EF (Hotels, Reservas)
11. Scaffolding de Identity (Register, Login, Logout)
12. Agregar rol automático en Register.cshtml.cs
13. Crear DashboardController + Vista
14. Crear ReportesController (QuestPDF)
15. Agregar HomeController con lógica de roles
16. Mejorar vistas con Bootstrap y español
```

---

## 📦 Paquetes NuGet Necesarios

Ejecutar en la Consola del Administrador de Paquetes (o terminal):

```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Microsoft.AspNetCore.Identity.UI
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design
dotnet add package Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore
dotnet add package QuestPDF
```

---

## 🏗️ Modelos de Datos

### ApplicationUser (hereda IdentityUser)

```csharp
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(100)]
    public string NombreCompleto { get; set; } = string.Empty;

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
}
```

### Hotel

```csharp
public class Hotel
{
    public int Id { get; set; }

    [Required][StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required][StringLength(200)]
    public string Direccion { get; set; } = string.Empty;

    [Required][Range(0.01, 10000)]
    public decimal PrecioPorNoche { get; set; }

    [Required]
    public string Descripcion { get; set; } = string.Empty;

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
}
```

### Reserva (con validaciones de fecha)

```csharp
public class Reserva : IValidatableObject
{
    public int Id { get; set; }

    [Required][DataType(DataType.Date)]
    public DateTime FechaInicio { get; set; }

    [Required][DataType(DataType.Date)]
    public DateTime FechaFin { get; set; }

    [Required]
    public string UsuarioId { get; set; } = string.Empty;

    [Required]
    public int HotelId { get; set; }

    [ForeignKey("UsuarioId")]
    public virtual ApplicationUser? Usuario { get; set; }

    [ForeignKey("HotelId")]
    public virtual Hotel? Hotel { get; set; }

    // Validación personalizada a nivel de modelo
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FechaFin <= FechaInicio)
            yield return new ValidationResult(
                "La fecha de fin debe ser mayor a la fecha de inicio.",
                new[] { nameof(FechaFin) });

        if (FechaInicio.Date < DateTime.Today)
            yield return new ValidationResult(
                "No se permiten reservas en fechas pasadas.",
                new[] { nameof(FechaInicio) });
    }
}
```

---

## 🗃️ ApplicationDbContext

```csharp
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Hotel> Hoteles { get; set; }
    public DbSet<Reserva> Reservas { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Reserva>()
            .HasOne(r => r.Usuario)
            .WithMany(u => u.Reservas)
            .HasForeignKey(r => r.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Reserva>()
            .HasOne(r => r.Hotel)
            .WithMany(h => h.Reservas)
            .HasForeignKey(r => r.HotelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
```

---

## ⚙️ Program.cs Correcto

```csharp
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// IMPORTANTE: Configurar QuestPDF ANTES de build()
QuestPDF.Settings.License = LicenseType.Community;

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// CRÍTICO: Usar AddIdentity (con roles), NO AddDefaultIdentity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireNonAlphanumeric = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultUI()
    .AddDefaultTokenProviders();

// CRÍTICO: Configurar las rutas de redireccionamiento de Identity
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Migraciones y Seeder automático al arrancar
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        context.Database.Migrate();
        await DbSeeder.SeedRolesAndAdminAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Error durante migración o seeder.");
    }
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();  // SIEMPRE antes de UseAuthorization
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapRazorPages();

app.Run();
```

---

## 🌱 DbSeeder

```csharp
public static class DbSeeder
{
    public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Crear roles si no existen
        foreach (var role in new[] { "Administrador", "Cliente" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Admin: crear O asegurar que tenga el rol
        var adminEmail = "admin@hotel.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail, Email = adminEmail,
                NombreCompleto = "Administrador", EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "Admin123!");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(adminUser, "Administrador");
        }
        else if (!await userManager.IsInRoleAsync(adminUser, "Administrador"))
        {
            // CRÍTICO: si el usuario existía sin rol, asignarlo
            await userManager.AddToRoleAsync(adminUser, "Administrador");
        }

        // Usuario cliente de prueba
        var clientEmail = "cliente@hotel.com";
        var clientUser = await userManager.FindByEmailAsync(clientEmail);
        if (clientUser == null)
        {
            clientUser = new ApplicationUser
            {
                UserName = clientEmail, Email = clientEmail,
                NombreCompleto = "Cliente Prueba", EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(clientUser, "Cliente123!");
            if (result.Succeeded)
                await userManager.AddToRoleAsync(clientUser, "Cliente");
        }

        // Hoteles semilla
        var dbContext = serviceProvider.GetRequiredService<ApplicationDbContext>();
        if (!dbContext.Hoteles.Any())
        {
            dbContext.Hoteles.AddRange(
                new Hotel { Nombre = "Hotel Paraíso", Direccion = "Av. Playa 123", PrecioPorNoche = 150m, Descripcion = "Resort 5 estrellas." },
                new Hotel { Nombre = "Business Hotel", Direccion = "Calle Central 45", PrecioPorNoche = 80m, Descripcion = "Ideal para negocios." },
                new Hotel { Nombre = "Cabañas del Bosque", Direccion = "Carretera Norte Km 15", PrecioPorNoche = 65m, Descripcion = "Naturaleza premium." }
            );
            await dbContext.SaveChangesAsync();
        }
    }
}
```

---

## 🎭 Registro con Rol Automático

En `Areas/Identity/Pages/Account/Register.cshtml.cs`, inyectar `RoleManager` y asignar rol:

```csharp
// Agregar al constructor:
private readonly RoleManager<IdentityRole> _roleManager;

// Agregar parámetro al constructor y asignar:
public RegisterModel(..., RoleManager<IdentityRole> roleManager)
{
    ... 
    _roleManager = roleManager;
}

// Agregar propiedad en InputModel:
[Required]
[StringLength(100)]
[Display(Name = "Nombre Completo")]
public string NombreCompleto { get; set; }

// En OnPostAsync, DESPUÉS de result.Succeeded:
user.NombreCompleto = Input.NombreCompleto;
// ...crear usuario...
if (result.Succeeded)
{
    if (!await _roleManager.RoleExistsAsync("Cliente"))
        await _roleManager.CreateAsync(new IdentityRole("Cliente"));
    await _userManager.AddToRoleAsync(user, "Cliente");
    // ... resto del código
}
```

---

## 🎯 HomeController con Lógica de Roles

```csharp
[AllowAnonymous]  // Público: todos pueden ver el home
public async Task<IActionResult> Index()
{
    // Admin va directo al dashboard
    if (User.IsInRole("Administrador"))
        return RedirectToAction("Index", "Dashboard");

    // Clientes y anónimos ven el catálogo
    var hoteles = await _context.Hoteles.ToListAsync();
    return View(hoteles);
}
```

---

## 🔒 Lógica de Autorización en Controladores

```csharp
// Solo Admin puede gestionar hoteles
[Authorize(Roles = "Administrador")]
public class HotelsController : Controller { ... }

// Solo Admin ve Dashboard y Reportes
[Authorize(Roles = "Administrador")]
public class DashboardController : Controller { ... }

// En ReservasController: solo algunas acciones requieren login
public class ReservasController : Controller
{
    // Index y Details son públicos (sin [Authorize])

    [Authorize]  // Solo acciones de escritura
    public IActionResult Create() { ... }

    [HttpPost][Authorize]
    public async Task<IActionResult> Create(...) { ... }
}
```

---

## 📄 QuestPDF — Regla Crítica para las Tablas

> [!CAUTION]
> El error más común con QuestPDF es un **crash fatal (código 0xffffffff)** causado por mal conteo de celdas en el header de las tablas.

**Regla:**
- Si defines **N columnas** con `ColumnsDefinition`, cada "fila" del header debe tener celdas que sumen exactamente **N**.
- ❌ **ERROR**: 4 columnas + 4 celdas normales + 1 celda `ColumnSpan(4)` = 8 → CRASH
- ✅ **CORRECTO**: 4 columnas + exactamente 4 celdas de header

```csharp
// ✅ CORRECTO — 4 columnas = 4 celdas en el header
table.ColumnsDefinition(c => {
    c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn(); c.RelativeColumn();
});
table.Header(h => {
    h.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Hotel").Bold();
    h.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Usuario").Bold();
    h.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Inicio").Bold();
    h.Cell().Background(Colors.Blue.Lighten3).Padding(5).Text("Fin").Bold();
    // NO agregar más celdas aquí
});

// Para el border decorativo, usar BorderBottom en cada celda, no una celda extra:
h.Cell().Background(...).Padding(5).BorderBottom(1).Text("Hotel").Bold();
```

---

## ⚠️ Errores Comunes y Soluciones

### ❌ Error 1: "Scheme already exists: Identity.Application"

**Causa:** Se usaron `AddDefaultIdentity` Y `AddIdentity` al mismo tiempo.

**Solución:** Usar SOLO `AddIdentity<ApplicationUser, IdentityRole>()`. El scaffolding de Identity genera `AddDefaultIdentity` automáticamente — hay que **borrar esa línea** que inserta.

---

### ❌ Error 2: Navbar no muestra links según rol (rol ignorado)

**Causa:** El usuario inició sesión antes de que el rol fuera asignado. La cookie de sesión anterior no contiene el claim del rol.

**Solución:**
1. Asegurar que en el `DbSeeder`, si el usuario ya existe pero no tiene rol, se lo asigna igualmente.
2. Después de reiniciar la app con el seeder corregido: **hacer Logout y volver a hacer Login**.

---

### ❌ Error 3: "Access Denied" para el Administrador

**Causas posibles:**
1. El usuario admin no tiene el rol en la BD.
2. Falta `builder.Services.ConfigureApplicationCookie(...)` en Program.cs.
3. Falta `app.UseAuthentication()` ANTES de `app.UseAuthorization()`.

**Verificación:**
```sql
SELECT u.Email, r.Name AS Rol
FROM AspNetUsers u
JOIN AspNetUserRoles ur ON u.Id = ur.UserId
JOIN AspNetRoles r ON r.Id = ur.RoleId
```

---

### ❌ Error 4: MSB3027 — "No se puede copiar ExamenPreview.exe"

**Causa:** La aplicación ya está corriendo (F5 anterior sigue activo).

**Solución:** Detener la aplicación (cuadrado rojo en Visual Studio) antes de compilar.

---

### ❌ Error 5: Advertencia de precisión decimal en EF Core

```
No store type was specified for the decimal property 'PrecioPorNoche'
```

**Solución:** En `OnModelCreating` o usando anotación en el modelo:

```csharp
[Column(TypeName = "decimal(10,2)")]
public decimal PrecioPorNoche { get; set; }
```

---

### ❌ Error 6: El dropdown de Hotel en Reservas muestra "Descripcion" en vez del Nombre

**Causa:** El SelectList usa el campo equivocado como "dataTextField".

**Solución:**
```csharp
// ❌ MAL
ViewData["HotelId"] = new SelectList(_context.Hoteles, "Id", "Descripcion");

// ✅ BIEN
ViewData["HotelId"] = new SelectList(_context.Hoteles, "Id", "Nombre");
```

---

### ❌ Error 7: UsuarioId obligatorio falla en formulario de Reserva

**Causa:** `[Required]` en `UsuarioId` pero el campo está oculto en el formulario (se asigna desde el servidor).

**Solución en el Controller:**
```csharp
public async Task<IActionResult> Create([Bind("Id,FechaInicio,FechaFin,HotelId")] Reserva reserva)
{
    reserva.UsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    ModelState.Remove("UsuarioId"); // remover validación del campo oculto
    ...
}
```

---

## 🔄 Flujo de Usuarios

| Tipo | Comportamiento |
|---|---|
| **No logueado** | Ve home con hoteles. Botón "Iniciar sesión para reservar". No puede entrar a `/Hotels` ni `/Dashboard`. |
| **Cliente** | Ve home con hoteles + botón "Reservar". Navbar muestra "Mis Reservas". No puede entrar a gestión de hoteles. |
| **Administrador** | Home redirige al Dashboard. Navega a "Gestionar Hoteles", "Reservas", "Dashboard". Puede descargar 3 PDFs. |

---

## 🗃️ Migraciones (Orden de Comandos)

En la **Consola del Administrador de Paquetes** (no terminal normal):

```powershell
# 1. Crear la migración inicial
Add-Migration InitialCreate

# 2. Aplicar a la BD
Update-Database

# Si hay errores de migración:
# Opción A: borrar la BD y volver a migrar
Drop-Database
Update-Database

# Opción B: agregar una nueva migración con los cambios
Add-Migration NombreDescriptivo
Update-Database
```

---

## 🧪 Checklist de Pruebas Funcionales

Antes de entregar, probar cada escenario:

- [ ] Entrar sin login → Ver hoteles sin poder reservar
- [ ] Registrar nuevo usuario → Asumir rol "Cliente" automáticamente
- [ ] Login como Cliente → Ver "Mis Reservas" en navbar, hacer reserva
- [ ] Intentar ir a `/Hotels` como Cliente → Acceso denegado
- [ ] Login como `admin@hotel.com` (pass: `Admin123!`) → Redirige al Dashboard
- [ ] En Dashboard ver métricas (hoteles, usuarios, reservas, gráfico por mes)
- [ ] Descargar los 3 PDFs desde el Dashboard → se descarga correctamente
- [ ] Crear hotel → aparece en la vista, en el home, y en el dropdown de reservas
- [ ] Crear reserva con fecha en el pasado → error de validación
- [ ] Crear reserva con fecha fin < inicio → error de validación
- [ ] Intentar reservar el mismo hotel en fechas solapadas → error

---

## 🛠️ Prompt Base para Usar con IA (ChatGPT / Gemini)

Cuando uses una IA para ayudarte durante el examen, comienza con este bloque de contexto:

```
Estoy desarrollando un Sistema Web de Reservas de Hoteles en ASP.NET Core MVC con:
- Entity Framework Core + SQL Server
- ASP.NET Core Identity con roles (Administrador, Cliente)
- QuestPDF para reportes
- Bootstrap 5 para la interfaz

REGLAS IMPORTANTES:
1. Usar AddIdentity<ApplicationUser, IdentityRole>(), NO AddDefaultIdentity
2. Siempre incluir ConfigureApplicationCookie con LoginPath y AccessDeniedPath
3. UseAuthentication() DEBE ir ANTES que UseAuthorization()
4. En QuestPDF: las celdas del header deben sumar exactamente N columnas definidas
5. El UsuarioId en Reservas se asigna en el controller desde User.FindFirstValue(ClaimTypes.NameIdentifier)
6. El Seeder debe verificar si el usuario ya existe Y si ya tiene el rol

[Pega aquí las instrucciones del docente]

Mi pregunta es: [tu pregunta específica]
```

---

## 📁 Estructura Final del Proyecto

```
ExamenPreview/
├── Areas/
│   └── Identity/
│       └── Pages/Account/
│           ├── Login.cshtml(.cs)
│           ├── Register.cshtml(.cs)    ← Modificado: NombreCompleto + rol auto
│           └── Logout.cshtml(.cs)
├── Controllers/
│   ├── HomeController.cs              ← Lógica de roles en Index()
│   ├── HotelsController.cs            ← [Authorize(Roles = "Administrador")]
│   ├── ReservasController.cs          ← [Authorize] solo en Create/Edit/Delete
│   ├── DashboardController.cs         ← [Authorize(Roles = "Administrador")]
│   └── ReportesController.cs          ← QuestPDF, 3 reportes
├── Data/
│   ├── ApplicationDbContext.cs
│   └── DbSeeder.cs
├── Models/
│   ├── ApplicationUser.cs             ← IdentityUser + NombreCompleto
│   ├── Hotel.cs
│   └── Reserva.cs                     ← IValidatableObject para fechas
├── Views/
│   ├── Home/Index.cshtml              ← Catálogo de hoteles (anónimo + cliente)
│   ├── Hotels/ (Create, Edit, Delete, Details, Index)
│   ├── Reservas/ (Create, Edit, Delete, Details, Index)
│   ├── Dashboard/Index.cshtml         ← Métricas + Chart.js + botones PDF
│   └── Shared/_Layout.cshtml          ← Navbar dinámico por rol
├── wwwroot/css/site.css               ← Estilos custom (Glassmorphism)
├── appsettings.json                   ← ConnectionString
└── Program.cs                         ← Configuración Identity + QuestPDF + Cookie
```
