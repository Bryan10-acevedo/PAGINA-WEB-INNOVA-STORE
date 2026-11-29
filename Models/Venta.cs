namespace Pagina_web.Models
{
    public class Venta
    {
        public int Id { get; set; }
        public int TelefonoId { get; set; }
        public Telefono? Telefono { get; set; }
        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }
        public int? ClienteId { get; set; }
        public Cliente? Cliente { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Total { get; set; }
        public DateTime FechaVenta { get; set; } = DateTime.Now;
        public bool Anulada { get; set; } = false;
    }
}