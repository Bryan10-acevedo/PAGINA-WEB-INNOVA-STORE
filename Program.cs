using Microsoft.EntityFrameworkCore;
using Pagina_web.Data;
using Pagina_web.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();

    if (!context.Telefonos.Any())
    {
        context.Telefonos.AddRange(
            new Telefono
            {
                Marca = "Apple",
                Modelo = "iPhone 16 Pro",
                Almacenamiento = "256 GB",
                Precio = 1199.00m,
                Stock = 10,
                ImagenUrl = "https://store.storeimages.cdn-apple.com/4982/as-images.apple.com/is/iphone-16-pro-finish-select-202409-6-3inch-naturaltitanium?wid=400&fmt=png-alpha",
                Activo = true
            },
            new Telefono
            {
                Marca = "Samsung",
                Modelo = "Galaxy S24 Ultra",
                Almacenamiento = "512 GB",
                Precio = 1299.00m,
                Stock = 8,
                ImagenUrl = "https://images.samsung.com/is/image/samsung/p6pim/latin/2401/gallery/latin-galaxy-s24-s928-sm-s928bztpgto-thumb-539573275",
                Activo = true
            },
            new Telefono
            {
                Marca = "Xiaomi",
                Modelo = "Redmi Note 13 Pro+",
                Almacenamiento = "256 GB",
                Precio = 420.00m,
                Stock = 4,
                ImagenUrl = "https://i02.appmifile.com/mi-com-product/fly-birds/redmi-note-13-pro-plus-5g/pc/img1.png",
                Activo = true
            }
        );
    }

    if (!context.Empleados.Any())
    {
        context.Empleados.AddRange(
            new Empleado
            {
                NombreCompleto = "Carlos Mendoza",
                Cargo = "Vendedor Senior",
                SalarioBase = 450.00m,
                Bonos = 0.00m,
                Deducciones = 25.00m,
                Activo = true
            },
            new Empleado
            {
                NombreCompleto = "Andrea López",
                Cargo = "Asesora de Ventas",
                SalarioBase = 400.00m,
                Bonos = 0.00m,
                Deducciones = 20.00m,
                Activo = true
            }
        );
    }

    context.SaveChanges();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Panel}/{id?}");

app.Run();