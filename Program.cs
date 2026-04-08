using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using System.Globalization;
using PrimerMomento.Models;

// 🔥 ESTO ES CORRECTO
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// 🔹 DB
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 🔹 Identity con roles
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultUI()
.AddDefaultTokenProviders();

// 🔹 Configuración de cookies
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// 🔥 VALIDACIONES EN ESPAÑOL (CLAVE)
builder.Services.AddControllersWithViews()
    .AddMvcOptions(options =>
    {
        options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(
            (value) => $"El valor '{value}' no es válido."
        );

        options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
            (name) => $"El campo {name} debe ser numérico."
        );
    });

builder.Services.AddRazorPages();

var app = builder.Build();

// 🔥 CULTURA (ARREGLA EL BUG DEL PRECIO)
var culture = new CultureInfo("es-BO");

culture.NumberFormat.NumberDecimalSeparator = ".";
culture.NumberFormat.CurrencyDecimalSeparator = ".";

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = new[] { culture },
    SupportedUICultures = new[] { culture }
};

app.UseRequestLocalization(localizationOptions);

// 🔹 PIPELINE CORRECTO
app.UseHttpsRedirection();
app.UseStaticFiles(); // 🔥 NECESARIO PARA CSS/JS
app.UseRouting();

app.UseAuthentication(); // 🔥 SIEMPRE ANTES
app.UseAuthorization();

// 🔹 RUTAS
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

// 🔹 SEEDER
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await DbSeeder.Seed(services);
}

app.Run();