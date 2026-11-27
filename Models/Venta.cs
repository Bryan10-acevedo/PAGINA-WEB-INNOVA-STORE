using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Pagina_web.Models
{
    public class Venta
    {
        public int Id { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;

        [Display(Name = "Teléfono")]
        public int TelefonoId { get; set; }
        public Telefono? Telefono { get; set; }

        [Display(Name = "Vendedor")]
        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }

        [Range(1, 100)]
        public int Cantidad { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Total { get; set; }

        public string Estado { get; set; } = "Completada";
    }
}