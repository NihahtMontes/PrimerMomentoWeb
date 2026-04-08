public class Cotizacion
{
    public int Id { get; set; }

    public string UsuarioId { get; set; } = string.Empty;

    public DateTime Fecha { get; set; } = DateTime.Now;

    public virtual ApplicationUser? Usuario { get; set; }

    public virtual ICollection<CotizacionDetalle> Detalles { get; set; } = new List<CotizacionDetalle>();
}