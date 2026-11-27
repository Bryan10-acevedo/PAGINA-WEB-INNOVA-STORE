using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Pagina_web.Models
{
    public class Empleado
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "Nombre Completo")]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required]
        public string Cargo { get; set; } = "Vendedor";

        [Display(Name = "Salario Base ($)")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SalarioBase { get; set; }

        [Display(Name = "Comisiones / Bonos ($)")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Bonos { get; set; } = 0;

        [Display(Name = "Deducciones ($)")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Deducciones { get; set; } = 0;

        public bool Activo { get; set; } = true;

        [NotMapped]
        [Display(Name = "Salario Neto")]
        public decimal SalarioNeto => SalarioBase + Bonos - Deducciones;
    }
}