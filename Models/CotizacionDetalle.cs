using System.ComponentModel.DataAnnotations.Schema;

public class CotizacionDetalle
{
    public int Id { get; set; }

    public int CotizacionId { get; set; }

    public int ProductoId { get; set; }

    public int Cantidad { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal PrecioUnitario { get; set; }

    public virtual Cotizacion? Cotizacion { get; set; }
    public virtual Producto? Producto { get; set; }
}