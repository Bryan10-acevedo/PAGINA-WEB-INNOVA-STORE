using Microsoft.EntityFrameworkCore;
using Pagina_web.Models;

namespace Pagina_web.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Telefono> Telefonos { get; set; }
        public DbSet<Empleado> Empleados { get; set; }
        public DbSet<Venta> Ventas { get; set; }
    }

    public class DatosTienda
    {
        public List<Telefono> Telefonos { get; set; } = new();
        public List<Empleado> Empleados { get; set; } = new();
        public List<Venta> Ventas { get; set; } = new();
    }
}