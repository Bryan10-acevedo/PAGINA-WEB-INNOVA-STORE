using Microsoft.AspNetCore.Mvc;
using Pagina_web.Data;
using Pagina_web.Models;

namespace Pagina_web.Controllers
{
    public class HomeController : Controller
    {
        private readonly TiendaStorage _storage;

        public HomeController(TiendaStorage storage)
        {
            _storage = storage;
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
            var datos = _storage.LeerDatos();
            return View(datos.Telefonos);
        }

        // --- PANEL PRIVADO ---
        public IActionResult Panel(int? telefonoId = null)
        {
            if (!EstaAutenticado())
                return RedirectToAction(nameof(Login));

            ViewBag.TelefonoSeleccionado = telefonoId;
            var datos = _storage.LeerDatos();
            return View(datos);
        }

        // --- ACCIONES DE INVENTARIO ---
        [HttpPost]
        public IActionResult AgregarTelefono(Telefono nuevo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(nuevo.Modelo))
            {
                _storage.AgregarTelefono(nuevo);
                TempData["Mensaje"] = $"Teléfono {nuevo.Marca} {nuevo.Modelo} agregado al inventario.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EditarTelefono(Telefono editado)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(editado.Modelo))
            {
                _storage.EditarTelefono(editado);
                TempData["Mensaje"] = $"Datos de {editado.Marca} {editado.Modelo} actualizados.";
            }
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EliminarTelefono(int id)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            _storage.EliminarTelefono(id);
            TempData["Mensaje"] = "Teléfono eliminado del inventario.";
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult SumarStock(int id, int cantidad)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            _storage.SumarStock(id, cantidad);
            TempData["Mensaje"] = "Stock actualizado correctamente.";
            TempData["TabActiva"] = "inventario";
            return RedirectToAction(nameof(Panel));
        }

        // --- ACCIONES DE VENTAS ---
        [HttpPost]
        public IActionResult RegistrarVenta(int telefonoId, int empleadoId, int cantidad)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            bool exito = _storage.RegistrarVenta(telefonoId, empleadoId, cantidad);
            if (exito)
                TempData["Mensaje"] = "Venta registrada. Se descontó el stock y se sumó la comisión al vendedor.";
            else
                TempData["Error"] = "No se pudo registrar la venta (verifica que haya stock disponible).";

            TempData["TabActiva"] = "ventas";
            return RedirectToAction(nameof(Panel));
        }

        // --- ACCIONES DE EMPLEADOS ---
        [HttpPost]
        public IActionResult AgregarEmpleado(Empleado nuevo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(nuevo.NombreCompleto))
            {
                _storage.AgregarEmpleado(nuevo);
                TempData["Mensaje"] = $"Empleado {nuevo.NombreCompleto} registrado.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EditarEmpleado(int id, string nombreCompleto, string cargo)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            if (!string.IsNullOrWhiteSpace(nombreCompleto))
            {
                _storage.EditarEmpleado(id, nombreCompleto, cargo);
                TempData["Mensaje"] = $"Información de {nombreCompleto} actualizada.";
            }
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult EliminarEmpleado(int id)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            _storage.EliminarEmpleado(id);
            TempData["Mensaje"] = "Empleado dado de baja del sistema.";
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }

        [HttpPost]
        public IActionResult ActualizarSalario(int id, decimal salarioBase, decimal bonos, decimal deducciones)
        {
            if (!EstaAutenticado()) return RedirectToAction(nameof(Login));

            _storage.ActualizarSalario(id, salarioBase, bonos, deducciones);
            TempData["Mensaje"] = "Salario y ajustes actualizados.";
            TempData["TabActiva"] = "salarios";
            return RedirectToAction(nameof(Panel));
        }
    }
}