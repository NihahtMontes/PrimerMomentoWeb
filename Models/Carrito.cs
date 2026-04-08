using System.ComponentModel.DataAnnotations;

public class Carrito
{
    public int Id { get; set; }

    [Required]
    public string UsuarioId { get; set; } = string.Empty;

    public virtual ApplicationUser? Usuario { get; set; }

    public virtual ICollection<CarritoItem> Items { get; set; } = new List<CarritoItem>();
}