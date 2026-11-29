namespace Pagina_web.Models
{
    public class Compra
    {
        public int Id { get; set; }
        public int ProveedorId { get; set; }
        public Proveedor? Proveedor { get; set; }
        public int TelefonoId { get; set; }
        public Telefono? Telefono { get; set; }
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal TotalCompra { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public DateTime FechaCompra { get; set; } = DateTime.Now;
        public bool Anulada { get; set; } = false;
    }
}