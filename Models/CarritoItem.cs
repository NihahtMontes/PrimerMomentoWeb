using System.ComponentModel.DataAnnotations;

public class CarritoItem
{
    public int Id { get; set; }

    public int CarritoId { get; set; }

    public int ProductoId { get; set; }

    [Required(ErrorMessage = "La cantidad es obligatoria")]
    [Range(1, 1000, ErrorMessage = "Cantidad inválida")]
    public int Cantidad { get; set; }

    public virtual Carrito? Carrito { get; set; }
    public virtual Producto? Producto { get; set; }


    public decimal Subtotal => Producto.Precio * Cantidad;


    public string? UsuarioId { get; internal set; }
}