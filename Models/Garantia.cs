namespace Pagina_web.Models
{
    public class Garantia
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }
        public int TelefonoId { get; set; }
        public Telefono? Telefono { get; set; }
        public int EmpleadoId { get; set; }
        public Empleado? Empleado { get; set; }
        public string NumeroSerieIMEI { get; set; } = string.Empty;
        public string DescripcionFalla { get; set; } = string.Empty;
        public string? DiagnosticoTecnico { get; set; }
        public string Estado { get; set; } = "En Revisión";
        public DateTime FechaIngreso { get; set; } = DateTime.Now;
    }
}