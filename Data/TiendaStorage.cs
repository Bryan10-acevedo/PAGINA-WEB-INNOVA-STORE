using Pagina_web.Models;
using System.Text.Json;

namespace Pagina_web.Data
{
    public class DatosTienda
    {
        public List<Telefono> Telefonos { get; set; } = new();
        public List<Empleado> Empleados { get; set; } = new();
        public List<Venta> Ventas { get; set; } = new();
    }

    public class TiendaStorage
    {
        private readonly string _rutaArchivo;
        private readonly object _bloqueo = new();

        public TiendaStorage(IWebHostEnvironment env)
        {
            var carpeta = Path.Combine(env.ContentRootPath, "Data");
            Directory.CreateDirectory(carpeta);
            _rutaArchivo = Path.Combine(carpeta, "tienda_datos.json");

            if (!File.Exists(_rutaArchivo))
            {
                InicializarDatosDeEjemplo();
            }
        }

        private void InicializarDatosDeEjemplo()
        {
            var datos = new DatosTienda
            {
                Telefonos = new List<Telefono>
                {
                    new Telefono { Id = 1, Marca = "Apple", Modelo = "iPhone 16 Pro", Almacenamiento = "256 GB", Precio = 1099.00m, Stock = 6, ImagenUrl = "https://placehold.co/400x260/111827/ffffff?text=iPhone+16+Pro" },
                    new Telefono { Id = 2, Marca = "Apple", Modelo = "iPhone 15", Almacenamiento = "128 GB", Precio = 749.00m, Stock = 10, ImagenUrl = "https://placehold.co/400x260/1f2937/ffffff?text=iPhone+15" },
                    new Telefono { Id = 3, Marca = "Samsung", Modelo = "Galaxy S24 Ultra", Almacenamiento = "512 GB", Precio = 1199.00m, Stock = 4, ImagenUrl = "https://placehold.co/400x260/0f172a/ffffff?text=Galaxy+S24+Ultra" },
                    new Telefono { Id = 4, Marca = "Samsung", Modelo = "Galaxy A55 5G", Almacenamiento = "256 GB", Precio = 399.00m, Stock = 14, ImagenUrl = "https://placehold.co/400x260/1e3a8a/ffffff?text=Galaxy+A55" },
                    new Telefono { Id = 5, Marca = "Xiaomi", Modelo = "Redmi Note 13 Pro+", Almacenamiento = "512 GB", Precio = 360.00m, Stock = 9, ImagenUrl = "https://placehold.co/400x260/334155/ffffff?text=Redmi+Note+13+Pro+" }
                },
                Empleados = new List<Empleado>
                {
                    new Empleado { Id = 1, NombreCompleto = "Carlos Mendoza", Cargo = "Vendedor Senior", SalarioBase = 450.00m, Bonos = 65.00m, Deducciones = 32.50m },
                    new Empleado { Id = 2, NombreCompleto = "Sofía Ramírez", Cargo = "Asesora de Ventas", SalarioBase = 400.00m, Bonos = 40.00m, Deducciones = 29.00m },
                    new Empleado { Id = 3, NombreCompleto = "Diego Morales", Cargo = "Técnico y Bodega", SalarioBase = 420.00m, Bonos = 25.00m, Deducciones = 30.00m }
                },
                Ventas = new List<Venta>()
            };

            GuardarDatos(datos);
        }

        public DatosTienda LeerDatos()
        {
            lock (_bloqueo)
            {
                var json = File.ReadAllText(_rutaArchivo);
                return JsonSerializer.Deserialize<DatosTienda>(json) ?? new DatosTienda();
            }
        }

        private void GuardarDatos(DatosTienda datos)
        {
            lock (_bloqueo)
            {
                var opciones = new JsonSerializerOptions { WriteIndented = true };
                var json = JsonSerializer.Serialize(datos, opciones);
                File.WriteAllText(_rutaArchivo, json);
            }
        }

        // --- TELÉFONOS (CRUD) ---
        public void AgregarTelefono(Telefono nuevo)
        {
            var datos = LeerDatos();
            nuevo.Id = datos.Telefonos.Any() ? datos.Telefonos.Max(t => t.Id) + 1 : 1;
            if (string.IsNullOrWhiteSpace(nuevo.ImagenUrl))
            {
                nuevo.ImagenUrl = $"https://placehold.co/400x260/1e293b/ffffff?text={Uri.EscapeDataString(nuevo.Modelo)}";
            }
            datos.Telefonos.Add(nuevo);
            GuardarDatos(datos);
        }

        public void EditarTelefono(Telefono editado)
        {
            var datos = LeerDatos();
            var tel = datos.Telefonos.FirstOrDefault(t => t.Id == editado.Id);
            if (tel != null)
            {
                tel.Marca = editado.Marca;
                tel.Modelo = editado.Modelo;
                tel.Almacenamiento = editado.Almacenamiento;
                tel.Precio = editado.Precio;
                tel.Stock = editado.Stock;
                tel.ImagenUrl = string.IsNullOrWhiteSpace(editado.ImagenUrl)
                    ? $"https://placehold.co/400x260/1e293b/ffffff?text={Uri.EscapeDataString(editado.Modelo)}"
                    : editado.ImagenUrl;
                GuardarDatos(datos);
            }
        }

        public void EliminarTelefono(int telefonoId)
        {
            var datos = LeerDatos();
            var tel = datos.Telefonos.FirstOrDefault(t => t.Id == telefonoId);
            if (tel != null)
            {
                datos.Telefonos.Remove(tel);
                GuardarDatos(datos);
            }
        }

        public void SumarStock(int telefonoId, int cantidadExtra)
        {
            var datos = LeerDatos();
            var tel = datos.Telefonos.FirstOrDefault(t => t.Id == telefonoId);
            if (tel != null && cantidadExtra > 0)
            {
                tel.Stock += cantidadExtra;
                GuardarDatos(datos);
            }
        }

        // --- EMPLEADOS Y SALARIOS (CRUD) ---
        public void AgregarEmpleado(Empleado nuevo)
        {
            var datos = LeerDatos();
            nuevo.Id = datos.Empleados.Any() ? datos.Empleados.Max(e => e.Id) + 1 : 1;
            datos.Empleados.Add(nuevo);
            GuardarDatos(datos);
        }

        public void EditarEmpleado(int empleadoId, string nombreCompleto, string cargo)
        {
            var datos = LeerDatos();
            var emp = datos.Empleados.FirstOrDefault(e => e.Id == empleadoId);
            if (emp != null)
            {
                emp.NombreCompleto = nombreCompleto;
                emp.Cargo = cargo;
                GuardarDatos(datos);
            }
        }

        public void EliminarEmpleado(int empleadoId)
        {
            var datos = LeerDatos();
            var emp = datos.Empleados.FirstOrDefault(e => e.Id == empleadoId);
            if (emp != null)
            {
                datos.Empleados.Remove(emp);
                GuardarDatos(datos);
            }
        }

        public void ActualizarSalario(int empleadoId, decimal salarioBase, decimal bonos, decimal deducciones)
        {
            var datos = LeerDatos();
            var emp = datos.Empleados.FirstOrDefault(e => e.Id == empleadoId);
            if (emp != null)
            {
                emp.SalarioBase = salarioBase;
                emp.Bonos = bonos;
                emp.Deducciones = deducciones;
                GuardarDatos(datos);
            }
        }

        // --- VENTAS ---
        public bool RegistrarVenta(int telefonoId, int empleadoId, int cantidad)
        {
            var datos = LeerDatos();
            var tel = datos.Telefonos.FirstOrDefault(t => t.Id == telefonoId);
            var emp = datos.Empleados.FirstOrDefault(e => e.Id == empleadoId);

            if (tel == null || emp == null || cantidad <= 0 || tel.Stock < cantidad)
                return false;

            decimal totalVenta = tel.Precio * cantidad;

            // Descuenta stock y suma 3% de comisión al vendedor
            tel.Stock -= cantidad;
            emp.Bonos += Math.Round(totalVenta * 0.03m, 2);

            datos.Ventas.Add(new Venta
            {
                Id = datos.Ventas.Any() ? datos.Ventas.Max(v => v.Id) + 1 : 1,
                Fecha = DateTime.Now,
                TelefonoId = tel.Id,
                Telefono = new Telefono { Id = tel.Id, Marca = tel.Marca, Modelo = tel.Modelo, Precio = tel.Precio },
                EmpleadoId = emp.Id,
                Empleado = new Empleado { Id = emp.Id, NombreCompleto = emp.NombreCompleto, Cargo = emp.Cargo },
                Cantidad = cantidad,
                Total = totalVenta
            });

            GuardarDatos(datos);
            return true;
        }
    }
}