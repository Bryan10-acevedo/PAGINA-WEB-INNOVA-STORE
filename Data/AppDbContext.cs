using Microsoft.EntityFrameworkCore;
using Pagina_web.Models;

namespace Pagina_web.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Marca> Marcas { get; set; }
        public DbSet<Telefono> Telefonos { get; set; }
        public DbSet<Empleado> Empleados { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Proveedor> Proveedores { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<Compra> Compras { get; set; }
        public DbSet<Garantia> Garantias { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Telefono>().Property(p => p.Precio).HasPrecision(18, 2);
            modelBuilder.Entity<Empleado>().Property(p => p.SalarioBase).HasPrecision(18, 2);
            modelBuilder.Entity<Empleado>().Property(p => p.Bonos).HasPrecision(18, 2);
            modelBuilder.Entity<Empleado>().Property(p => p.Deducciones).HasPrecision(18, 2);
            modelBuilder.Entity<Venta>().Property(p => p.PrecioUnitario).HasPrecision(18, 2);
            modelBuilder.Entity<Venta>().Property(p => p.Total).HasPrecision(18, 2);
            modelBuilder.Entity<Compra>().Property(p => p.CostoUnitario).HasPrecision(18, 2);
            modelBuilder.Entity<Compra>().Property(p => p.TotalCompra).HasPrecision(18, 2);

            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Telefono).WithMany().HasForeignKey(v => v.TelefonoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Empleado).WithMany().HasForeignKey(v => v.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Proveedor).WithMany().HasForeignKey(c => c.ProveedorId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Compra>()
                .HasOne(c => c.Telefono).WithMany().HasForeignKey(c => c.TelefonoId).OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Garantia>()
                .HasOne(g => g.Cliente).WithMany().HasForeignKey(g => g.ClienteId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Garantia>()
                .HasOne(g => g.Telefono).WithMany().HasForeignKey(g => g.TelefonoId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Garantia>()
                .HasOne(g => g.Empleado).WithMany().HasForeignKey(g => g.EmpleadoId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}