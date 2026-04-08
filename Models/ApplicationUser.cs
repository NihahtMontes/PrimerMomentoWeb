using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

public class ApplicationUser : IdentityUser
{
    [Required(ErrorMessage = "El nombre completo es obligatorio")]
    [StringLength(100)]
    [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑ\s]+$", ErrorMessage = "Solo se permiten letras")]
    public string NombreCompleto { get; set; } = string.Empty;

    public virtual ICollection<Cotizacion> Cotizaciones { get; set; } = new List<Cotizacion>();
}