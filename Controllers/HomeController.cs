using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pagina_web.Data;
using Pagina_web.Models;

namespace Pagina_web.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        private bool EstaAutenticado()
        {
            return HttpContext.Session.GetString("AdminAutenticado") == "true";
        }

        // --- LOGIN Y LOGOUT ---
        [HttpGet]
        public IActionResult Login()
        {
            if (EstaAutenticado())
                return RedirectToAction(nameof(Panel));

            return View();
        }

        [HttpPost]
        public IActionResult Login(string usuario, string clave)
        {
            if (usuario == "admin" && clave == "admin123")
            {
                HttpContext.Session.SetString("AdminAutenticado", "true");
                return RedirectToAction(nameof(Panel));
            }

            ViewBag.Error = "Usuario o contraseña incorrectos.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Remove("AdminAutenticado");
            return RedirectToAction(nameof(Login));
        }

        // --- CATÁLOGO PÚBLICO ---
        public IActionResult Index()
        {
            var telefonos = _context.Telefonos
                .Where(t => t.Activo)
                .ToList();
            return View(telefonos);
        }

        // --- PANEL PRIVADO ---
        public IActionResult Panel(int? telefonoId = null)
        {
            if (!EstaAutenticado())
                return RedirectToAction(nameof(Login));

            ViewBag.TelefonoSeleccionado = telefonoId;

            var datos = new DatosTienda
            {
                Telefonos = _context.Telefonos.Where(t => t.Activo).ToList(),
                Empleados = _context.Empleados.Where(e => e.Activo).ToList(),
                Ventas = _context.Ventas
                    .Include(v => v.Telefono)
                    .Include(v => v.Empleado)
                    .OrderByDescending(v => v.Fecha)
                    .ToList()
            };

            return View(datos);
        }

        // --- ACCIONES DE INVENTARIO (CRUD SQL SERVER) ---
        [HttpPost]
        public IActionResult AgregarTelefono(Telefono nuevo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(nuevo.Modelo))
            {
                nuevo.Activo = true;
                nuevo.ImagenUrl ??= string.Empty;
                _context.Telefonos.Add(nuevo);
                _context.SaveChanges();
                TempData["Mensaje"] = $"Teléfono {nuevo.Marca} {nuevo.Modelo} agregado al inventario.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EditarTelefono(Telefono editado)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var tel = _context.Telefonos.Find(editado.Id);
            if (tel != null && !string.IsNullOrWhiteSpace(editado.Modelo))
            {
                tel.Marca = editado.Marca;
                tel.Modelo = editado.Modelo;
                tel.Almacenamiento = editado.Almacenamiento;
                tel.Precio = editado.Precio;
                tel.Stock = editado.Stock;
                tel.ImagenUrl = editado.ImagenUrl ?? string.Empty;
                _context.SaveChanges();
                TempData["Mensaje"] = $"Datos de {tel.Marca} {tel.Modelo} actualizados.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EliminarTelefono(int id)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var tel = _context.Telefonos.Find(id);
            if (tel != null)
            {
                bool tieneVentas = _context.Ventas.Any(v => v.TelefonoId == id);
                if (tieneVentas)
                    tel.Activo = false;
                else
                    _context.Telefonos.Remove(tel);

                _context.SaveChanges();
                TempData["Mensaje"] = "Teléfono eliminado del inventario.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult SumarStock(int id, int cantidad)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var tel = _context.Telefonos.Find(id);
            if (tel != null && cantidad > 0)
            {
                tel.Stock += cantidad;
                _context.SaveChanges();
                TempData["Mensaje"] = "Stock actualizado correctamente.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        // --- ACCIONES DE VENTAS (REGISTRAR, EDITAR, ANULAR) ---
        [HttpPost]
        public IActionResult RegistrarVenta(int telefonoId, int empleadoId, int cantidad)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var tel = _context.Telefonos.FirstOrDefault(t => t.Id == telefonoId && t.Activo);
            var emp = _context.Empleados.FirstOrDefault(e => e.Id == empleadoId && e.Activo);

            if (tel != null && emp != null && cantidad > 0 && tel.Stock >= cantidad)
            {
                tel.Stock -= cantidad;

                var venta = new Venta
                {
                    Fecha = DateTime.Now,
                    TelefonoId = telefonoId,
                    EmpleadoId = empleadoId,
                    Cantidad = cantidad,
                    Total = tel.Precio * cantidad,
                    Estado = "Completada"
                };

                _context.Ventas.Add(venta);
                _context.SaveChanges();
                TempData["Mensaje"] = "Venta registrada en SQL Server y stock descontado.";
            }
            else
            {
                TempData["Error"] = "No se pudo registrar la venta (verifica que haya stock disponible).";
            }

            TempData["TabActiva"] = "ventas";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EditarVenta(int id, int telefonoId, int empleadoId, int cantidad)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var venta = _context.Ventas.FirstOrDefault(v => v.Id == id);
            if (venta == null || venta.Estado == "Anulada")
            {
                TempData["Error"] = "No se puede editar una venta inexistente o anulada.";
                TempData["TabActiva"] = "ventas";
                return RedirectToAction(nameof(Panel));
            }

            var telAnterior = _context.Telefonos.Find(venta.TelefonoId);
            var telNuevo = _context.Telefonos.Find(telefonoId);
            var empNuevo = _context.Empleados.Find(empleadoId);

            if (telAnterior == null || telNuevo == null || empNuevo == null || cantidad <= 0)
            {
                TempData["Error"] = "Datos inválidos para editar la venta.";
                TempData["TabActiva"] = "ventas";
                return RedirectToAction(nameof(Panel));
            }

            int stockDisponible = (venta.TelefonoId == telefonoId)
                ? telNuevo.Stock + venta.Cantidad
                : telNuevo.Stock;

            if (stockDisponible < cantidad)
            {
                TempData["Error"] = $"Stock insuficiente. Disponible para este cambio: {stockDisponible} unid.";
                TempData["TabActiva"] = "ventas";
                return RedirectToAction(nameof(Panel));
            }

            // Devolver stock anterior y descontar el nuevo
            telAnterior.Stock += venta.Cantidad;
            telNuevo.Stock -= cantidad;

            venta.TelefonoId = telefonoId;
            venta.EmpleadoId = empleadoId;
            venta.Cantidad = cantidad;
            venta.Total = telNuevo.Precio * cantidad;

            _context.SaveChanges();
            TempData["Mensaje"] = $"Venta #{venta.Id} actualizada y stock ajustado.";
            TempData["TabActiva"] = "ventas";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult AnularVenta(int id)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var venta = _context.Ventas.FirstOrDefault(v => v.Id == id);
            if (venta != null && venta.Estado != "Anulada")
            {
                venta.Estado = "Anulada";

                var tel = _context.Telefonos.Find(venta.TelefonoId);
                if (tel != null)
                {
                    tel.Stock += venta.Cantidad;
                }

                _context.SaveChanges();
                TempData["Mensaje"] = $"Venta #{venta.Id} anulada y {venta.Cantidad} unidad(es) devueltas al stock.";
            }

            TempData["TabActiva"] = "ventas";
            return RedirectToAction(nameof(Panel));
        }

        // --- ACCIONES DE EMPLEADOS (CRUD SQL SERVER) ---
        [HttpPost]
        public IActionResult AgregarEmpleado(Empleado nuevo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(nuevo.NombreCompleto))
            {
                nuevo.Activo = true;
                _context.Empleados.Add(nuevo);
                _context.SaveChanges();
                TempData["Mensaje"] = $"Empleado {nuevo.NombreCompleto} registrado.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EditarEmpleado(int id, string nombreCompleto, string cargo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var emp = _context.Empleados.Find(id);
            if (emp != null && !string.IsNullOrWhiteSpace(nombreCompleto))
            {
                emp.NombreCompleto = nombreCompleto;
                emp.Cargo = cargo;
                _context.SaveChanges();
                TempData["Mensaje"] = $"Información de {nombreCompleto} actualizada.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EliminarEmpleado(int id)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var emp = _context.Empleados.Find(id);
            if (emp != null)
            {
                bool tieneVentas = _context.Ventas.Any(v => v.EmpleadoId == id);
                if (tieneVentas)
                    emp.Activo = false;
                else
                    _context.Empleados.Remove(emp);

                _context.SaveChanges();
                TempData["Mensaje"] = "Empleado dado de baja del sistema.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult ActualizarSalario(int id, decimal salarioBase, decimal bonos, decimal deducciones)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            var emp = _context.Empleados.Find(id);
            if (emp != null)
            {
                emp.SalarioBase = salarioBase;
                emp.Bonos = bonos;
                emp.Deducciones = deducciones;
                _context.SaveChanges();
                TempData["Mensaje"] = "Salario y ajustes actualizados.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }
    }
}