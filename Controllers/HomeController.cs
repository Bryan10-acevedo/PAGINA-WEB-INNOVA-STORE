using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pagina_web.Data;
using Pagina_web.Models;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Pagina_web.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        // CATÁLOGO DE TIENDA
        public async Task<IActionResult> Index()
        {
            var telefonos = await _context.Telefonos
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderByDescending(t => t.Id)
                .ToListAsync();

            ViewBag.Empleados = await _context.Empleados
                .AsNoTracking()
                .Where(e => e.Activo)
                .OrderBy(e => e.NombreCompleto)
                .ToListAsync();

            ViewBag.Clientes = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderBy(c => c.NombreCompleto)
                .ToListAsync();

            ViewBag.AdminLogueado = HttpContext.Session.GetString("AdminLogueado") == "true";

            return View(telefonos);
        }

        // REGISTRAR VENTA DESDE EL CARRITO EN UN SOLO RECIBO UNIFICADO
        [HttpPost]
        public async Task<IActionResult> RegistrarVentaCarrito(List<int> telefonoIds, List<int> cantidades, int empleadoId, int? clienteId, string? claveAutorizacion)
        {
            bool esAdmin = HttpContext.Session.GetString("AdminLogueado") == "true";
            if (!esAdmin)
            {
                if (claveAutorizacion?.Trim() != "admin123")
                {
                    TempData["VentaError"] = "Clave de autorización incorrecta. Solo personal autorizado puede registrar ventas.";
                    return RedirectToAction("Index");
                }
                HttpContext.Session.SetString("AdminLogueado", "true");
            }

            if (telefonoIds == null || cantidades == null || telefonoIds.Count == 0 || telefonoIds.Count != cantidades.Count)
            {
                TempData["VentaError"] = "El carrito está vacío o contiene datos inválidos.";
                return RedirectToAction("Index");
            }

            var emp = await _context.Empleados.FindAsync(empleadoId);
            if (emp == null || !emp.Activo)
            {
                TempData["VentaError"] = "Debe seleccionar un vendedor autorizado válido.";
                return RedirectToAction("Index");
            }

            var itemsAgrupados = telefonoIds
                .Select((id, idx) => new { TelefonoId = id, Cantidad = cantidades[idx] })
                .GroupBy(x => x.TelefonoId)
                .Select(g => new { TelefonoId = g.Key, Cantidad = g.Sum(i => i.Cantidad) })
                .ToList();

            var telefonosDb = new List<(Telefono Tel, int Cantidad)>();
            foreach (var item in itemsAgrupados)
            {
                var tel = await _context.Telefonos.FindAsync(item.TelefonoId);
                if (tel == null || !tel.Activo || item.Cantidad <= 0 || item.Cantidad > tel.Stock)
                {
                    TempData["VentaError"] = tel == null
                        ? "Uno de los teléfonos del carrito ya no está disponible."
                        : $"Stock insuficiente para {tel.Marca} {tel.Modelo} (disponibles: {tel.Stock}).";
                    return RedirectToAction("Index");
                }
                telefonosDb.Add((tel, item.Cantidad));
            }

            decimal granTotal = 0m;
            int totalEquipos = 0;
            int? clienteValido = (clienteId.HasValue && clienteId.Value > 0) ? clienteId : null;
            Cliente? clienteObj = clienteValido.HasValue ? await _context.Clientes.FindAsync(clienteValido.Value) : null;
            DateTime fechaOperacion = DateTime.Now;

            var ventasGeneradas = new List<(Venta Venta, Telefono Tel)>();

            foreach (var (tel, cant) in telefonosDb)
            {
                decimal subtotal = tel.Precio * cant;
                var venta = new Venta
                {
                    TelefonoId = tel.Id,
                    EmpleadoId = emp.Id,
                    ClienteId = clienteValido,
                    Cantidad = cant,
                    PrecioUnitario = tel.Precio,
                    Total = subtotal,
                    FechaVenta = fechaOperacion,
                    Anulada = false
                };

                tel.Stock -= cant;
                emp.Bonos += Math.Round(subtotal * 0.03m, 2);
                granTotal += subtotal;
                totalEquipos += cant;

                _context.Ventas.Add(venta);
                ventasGeneradas.Add((venta, tel));
            }

            await _context.SaveChangesAsync();

            string numeroRecibo = $"REC-{ventasGeneradas.First().Venta.Id:D5}";

            var reciboUnico = new
            {
                NumeroRecibo = numeroRecibo,
                Fecha = fechaOperacion.ToString("dd/MM/yyyy hh:mm tt"),
                Vendedor = emp.NombreCompleto,
                CargoVendedor = emp.Cargo,
                Cliente = clienteObj != null ? $"{clienteObj.NombreCompleto} (DUI: {clienteObj.DUI})" : "Consumidor Final",
                TotalEquipos = totalEquipos,
                GranTotal = granTotal,
                Items = ventasGeneradas.Select(x => new
                {
                    Marca = x.Tel.Marca,
                    Modelo = x.Tel.Modelo,
                    Almacenamiento = x.Tel.Almacenamiento,
                    Cantidad = x.Venta.Cantidad,
                    PrecioUnitario = x.Venta.PrecioUnitario,
                    Subtotal = x.Venta.Total
                }).ToList()
            };

            TempData["ReciboJson"] = JsonSerializer.Serialize(reciboUnico);
            TempData["VentaExitosa"] = $"Recibo {numeroRecibo} emitido por {emp.NombreCompleto} ({totalEquipos} equipo(s) • Total: ${granTotal:N2}).";
            TempData["LimpiarCarrito"] = "true";
            return RedirectToAction("Index");
        }

        // AUTENTICACIÓN
        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string usuario, string clave)
        {
            if (usuario?.Trim() == "admin" && clave?.Trim() == "admin123")
            {
                HttpContext.Session.SetString("AdminLogueado", "true");
                return RedirectToAction("Panel");
            }
            ViewBag.Error = "Credenciales incorrectas.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        // PANEL PRINCIPAL (DASHBOARD + 8 FORMULARIOS OPTIMIZADOS)
        public async Task<IActionResult> Panel(int? telefonoId = null)
        {
            if (HttpContext.Session.GetString("AdminLogueado") != "true")
                return RedirectToAction("Login");

            ViewBag.TelefonoPreseleccionado = telefonoId;
            ViewBag.Marcas = await _context.Marcas.AsNoTracking().Where(m => m.Activo).OrderBy(m => m.Nombre).ToListAsync();
            ViewBag.Telefonos = await _context.Telefonos.AsNoTracking().Where(t => t.Activo).OrderByDescending(t => t.Id).ToListAsync();
            ViewBag.Empleados = await _context.Empleados.AsNoTracking().Where(e => e.Activo).OrderByDescending(e => e.Id).ToListAsync();
            ViewBag.Clientes = await _context.Clientes.AsNoTracking().Where(c => c.Activo).OrderByDescending(c => c.Id).ToListAsync();
            ViewBag.Proveedores = await _context.Proveedores.AsNoTracking().Where(p => p.Activo).OrderByDescending(p => p.Id).ToListAsync();

            ViewBag.Ventas = await _context.Ventas.AsNoTracking().AsSplitQuery()
                .Include(v => v.Telefono)
                .Include(v => v.Empleado)
                .Include(v => v.Cliente)
                .OrderByDescending(v => v.FechaVenta)
                .ToListAsync();

            ViewBag.Compras = await _context.Compras.AsNoTracking().AsSplitQuery()
                .Include(c => c.Proveedor)
                .Include(c => c.Telefono)
                .OrderByDescending(c => c.FechaCompra)
                .ToListAsync();

            ViewBag.Garantias = await _context.Garantias.AsNoTracking().AsSplitQuery()
                .Include(g => g.Cliente)
                .Include(g => g.Telefono)
                .Include(g => g.Empleado)
                .OrderByDescending(g => g.FechaIngreso)
                .ToListAsync();

            return View();
        }

        // =========================================================
        // 1. CRUD INTERMEDIO: VENTAS
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> RegistrarVenta(int telefonoId, int empleadoId, int? clienteId, int cantidad)
        {
            TempData["TabActiva"] = "ventas";
            var tel = await _context.Telefonos.FindAsync(telefonoId);
            var emp = await _context.Empleados.FindAsync(empleadoId);

            if (tel == null || !tel.Activo || emp == null || !emp.Activo)
            {
                TempData["Error"] = "Debe seleccionar un teléfono y un vendedor válidos.";
                return RedirectToAction("Panel");
            }
            if (cantidad <= 0 || cantidad > tel.Stock)
            {
                TempData["Error"] = $"Cantidad inválida. Stock disponible para {tel.Modelo}: {tel.Stock} unidades.";
                return RedirectToAction("Panel");
            }

            var venta = new Venta
            {
                TelefonoId = telefonoId,
                EmpleadoId = empleadoId,
                ClienteId = (clienteId.HasValue && clienteId.Value > 0) ? clienteId : null,
                Cantidad = cantidad,
                PrecioUnitario = tel.Precio,
                Total = tel.Precio * cantidad,
                FechaVenta = DateTime.Now,
                Anulada = false
            };

            tel.Stock -= cantidad;
            emp.Bonos += Math.Round(venta.Total * 0.03m, 2);

            _context.Ventas.Add(venta);
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Venta #{venta.Id} registrada por ${venta.Total:N2}. Stock actualizado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarVenta(int id, int telefonoId, int empleadoId, int? clienteId, int cantidad)
        {
            TempData["TabActiva"] = "ventas";
            var venta = await _context.Ventas.Include(v => v.Telefono).Include(v => v.Empleado).FirstOrDefaultAsync(v => v.Id == id);
            if (venta == null || venta.Anulada)
            {
                TempData["Error"] = "No se puede editar una venta inexistente o anulada.";
                return RedirectToAction("Panel");
            }
            if (cantidad <= 0)
            {
                TempData["Error"] = "La cantidad debe ser mayor a 0.";
                return RedirectToAction("Panel");
            }

            if (venta.Telefono != null) venta.Telefono.Stock += venta.Cantidad;
            if (venta.Empleado != null) venta.Empleado.Bonos = Math.Max(0, venta.Empleado.Bonos - Math.Round(venta.Total * 0.03m, 2));

            var nuevoTel = await _context.Telefonos.FindAsync(telefonoId);
            var nuevoEmp = await _context.Empleados.FindAsync(empleadoId);

            if (nuevoTel == null || nuevoEmp == null || cantidad > nuevoTel.Stock)
            {
                if (venta.Telefono != null) venta.Telefono.Stock -= venta.Cantidad;
                if (venta.Empleado != null) venta.Empleado.Bonos += Math.Round(venta.Total * 0.03m, 2);
                TempData["Error"] = "Stock insuficiente en el equipo seleccionado para actualizar la venta.";
                return RedirectToAction("Panel");
            }

            venta.TelefonoId = telefonoId;
            venta.EmpleadoId = empleadoId;
            venta.ClienteId = (clienteId.HasValue && clienteId.Value > 0) ? clienteId : null;
            venta.Cantidad = cantidad;
            venta.PrecioUnitario = nuevoTel.Precio;
            venta.Total = nuevoTel.Precio * cantidad;

            nuevoTel.Stock -= cantidad;
            nuevoEmp.Bonos += Math.Round(venta.Total * 0.03m, 2);

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Venta #{venta.Id} actualizada correctamente.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> AnularVenta(int id)
        {
            TempData["TabActiva"] = "ventas";
            var venta = await _context.Ventas.Include(v => v.Telefono).Include(v => v.Empleado).FirstOrDefaultAsync(v => v.Id == id);
            if (venta == null || venta.Anulada)
            {
                TempData["Error"] = "La venta ya se encuentra anulada.";
                return RedirectToAction("Panel");
            }

            venta.Anulada = true;
            if (venta.Telefono != null) venta.Telefono.Stock += venta.Cantidad;
            if (venta.Empleado != null) venta.Empleado.Bonos = Math.Max(0, venta.Empleado.Bonos - Math.Round(venta.Total * 0.03m, 2));

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Venta #{venta.Id} anulada. Se devolvieron {venta.Cantidad} unidades al inventario.";
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 2. CRUD INTERMEDIO: COMPRAS A PROVEEDOR (SUMA STOCK)
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> RegistrarCompra(int proveedorId, int telefonoId, int cantidad, decimal costoUnitario, string numeroFactura)
        {
            TempData["TabActiva"] = "compras";
            if (string.IsNullOrWhiteSpace(numeroFactura) || cantidad <= 0 || costoUnitario <= 0)
            {
                TempData["Error"] = "Complete todos los campos de compra con valores mayores a cero.";
                return RedirectToAction("Panel");
            }

            var prov = await _context.Proveedores.FindAsync(proveedorId);
            var tel = await _context.Telefonos.FindAsync(telefonoId);
            if (prov == null || tel == null)
            {
                TempData["Error"] = "Seleccione un proveedor y un equipo válidos.";
                return RedirectToAction("Panel");
            }

            var compra = new Compra
            {
                ProveedorId = proveedorId,
                TelefonoId = telefonoId,
                Cantidad = cantidad,
                CostoUnitario = costoUnitario,
                TotalCompra = cantidad * costoUnitario,
                NumeroFactura = numeroFactura.Trim().ToUpper(),
                FechaCompra = DateTime.Now,
                Anulada = false
            };

            tel.Stock += cantidad;
            _context.Compras.Add(compra);
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Compra {compra.NumeroFactura} registrada. +{cantidad} unidades añadidas a {tel.Modelo}.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarCompra(int id, int proveedorId, int cantidad, decimal costoUnitario, string numeroFactura)
        {
            TempData["TabActiva"] = "compras";
            var compra = await _context.Compras.Include(c => c.Telefono).FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null || compra.Anulada)
            {
                TempData["Error"] = "No se puede editar una compra anulada.";
                return RedirectToAction("Panel");
            }
            if (string.IsNullOrWhiteSpace(numeroFactura) || cantidad <= 0 || costoUnitario <= 0)
            {
                TempData["Error"] = "Datos de compra inválidos.";
                return RedirectToAction("Panel");
            }

            int diferencia = cantidad - compra.Cantidad;
            if (compra.Telefono != null && (compra.Telefono.Stock + diferencia) < 0)
            {
                TempData["Error"] = "No se puede reducir la compra porque esas unidades ya fueron vendidas.";
                return RedirectToAction("Panel");
            }

            if (compra.Telefono != null) compra.Telefono.Stock += diferencia;
            compra.ProveedorId = proveedorId;
            compra.Cantidad = cantidad;
            compra.CostoUnitario = costoUnitario;
            compra.TotalCompra = cantidad * costoUnitario;
            compra.NumeroFactura = numeroFactura.Trim().ToUpper();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Compra #{compra.Id} actualizada y stock recalculado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> AnularCompra(int id)
        {
            TempData["TabActiva"] = "compras";
            var compra = await _context.Compras.Include(c => c.Telefono).FirstOrDefaultAsync(c => c.Id == id);
            if (compra == null || compra.Anulada)
            {
                TempData["Error"] = "Compra inválida o ya anulada.";
                return RedirectToAction("Panel");
            }
            if (compra.Telefono != null && compra.Telefono.Stock < compra.Cantidad)
            {
                TempData["Error"] = "No se puede anular la compra porque parte del lote ya se vendió.";
                return RedirectToAction("Panel");
            }

            compra.Anulada = true;
            if (compra.Telefono != null) compra.Telefono.Stock -= compra.Cantidad;
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Compra {compra.NumeroFactura} anulada y descontada del stock.";
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 3. CRUD INTERMEDIO: GARANTÍAS Y SOPORTE TÉCNICO
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> RegistrarGarantia(int clienteId, int telefonoId, int empleadoId, string numeroSerieIMEI, string descripcionFalla)
        {
            TempData["TabActiva"] = "garantias";
            if (string.IsNullOrWhiteSpace(numeroSerieIMEI) || numeroSerieIMEI.Trim().Length < 8 || string.IsNullOrWhiteSpace(descripcionFalla))
            {
                TempData["Error"] = "Ingrese un IMEI/Serie válido (mínimo 8 caracteres) y describa la falla.";
                return RedirectToAction("Panel");
            }

            var garantia = new Garantia
            {
                ClienteId = clienteId,
                TelefonoId = telefonoId,
                EmpleadoId = empleadoId,
                NumeroSerieIMEI = numeroSerieIMEI.Trim().ToUpper(),
                DescripcionFalla = descripcionFalla.Trim(),
                DiagnosticoTecnico = "Pendiente de diagnóstico",
                Estado = "En Revisión",
                FechaIngreso = DateTime.Now
            };

            _context.Garantias.Add(garantia);
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Ticket de garantía #{garantia.Id} generado correctamente.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarGarantia(int id, int empleadoId, string diagnosticoTecnico, string estado)
        {
            TempData["TabActiva"] = "garantias";
            var garantia = await _context.Garantias.FindAsync(id);
            if (garantia == null)
            {
                TempData["Error"] = "Ticket de garantía no encontrado.";
                return RedirectToAction("Panel");
            }

            garantia.EmpleadoId = empleadoId;
            garantia.DiagnosticoTecnico = string.IsNullOrWhiteSpace(diagnosticoTecnico) ? "Sin observaciones" : diagnosticoTecnico.Trim();
            garantia.Estado = string.IsNullOrWhiteSpace(estado) ? "En Revisión" : estado.Trim();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Ticket de garantía #{garantia.Id} actualizado a '{garantia.Estado}'.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarGarantia(int id)
        {
            TempData["TabActiva"] = "garantias";
            var garantia = await _context.Garantias.FindAsync(id);
            if (garantia != null)
            {
                _context.Garantias.Remove(garantia);
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Ticket de garantía #{id} eliminado.";
            }
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 4. CRUD BÁSICO: TELÉFONOS (INVENTARIO)
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> AgregarTelefono(string marca, string modelo, string almacenamiento, decimal precio, int stock, string? imagenUrl)
        {
            TempData["TabActiva"] = "inventario";
            if (string.IsNullOrWhiteSpace(marca) || string.IsNullOrWhiteSpace(modelo) || string.IsNullOrWhiteSpace(almacenamiento) || precio <= 0 || stock < 0)
            {
                TempData["Error"] = "Verifique marca, modelo, almacenamiento y que precio > 0 y stock >= 0.";
                return RedirectToAction("Panel");
            }

            _context.Telefonos.Add(new Telefono
            {
                Marca = marca.Trim(),
                Modelo = modelo.Trim(),
                Almacenamiento = almacenamiento.Trim(),
                Precio = precio,
                Stock = stock,
                ImagenUrl = string.IsNullOrWhiteSpace(imagenUrl) ? "https://via.placeholder.com/210?text=Smartphone" : imagenUrl.Trim(),
                Activo = true
            });
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Equipo {marca} {modelo} agregado al inventario.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarTelefono(int id, string marca, string modelo, string almacenamiento, decimal precio, int stock, string? imagenUrl)
        {
            TempData["TabActiva"] = "inventario";
            var tel = await _context.Telefonos.FindAsync(id);
            if (tel == null || string.IsNullOrWhiteSpace(marca) || string.IsNullOrWhiteSpace(modelo) || precio <= 0 || stock < 0)
            {
                TempData["Error"] = "Datos inválidos al actualizar el equipo.";
                return RedirectToAction("Panel");
            }

            tel.Marca = marca.Trim();
            tel.Modelo = modelo.Trim();
            tel.Almacenamiento = almacenamiento.Trim();
            tel.Precio = precio;
            tel.Stock = stock;
            if (!string.IsNullOrWhiteSpace(imagenUrl)) tel.ImagenUrl = imagenUrl.Trim();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Equipo {tel.Modelo} actualizado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarTelefono(int id)
        {
            TempData["TabActiva"] = "inventario";
            var tel = await _context.Telefonos.FindAsync(id);
            if (tel != null)
            {
                tel.Activo = false;
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Equipo {tel.Modelo} dado de baja.";
            }
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 5. CRUD BÁSICO: EMPLEADOS
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> AgregarEmpleado(string nombreCompleto, string cargo, decimal salarioBase, decimal bonos, decimal deducciones)
        {
            TempData["TabActiva"] = "empleados";
            if (string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(cargo) || salarioBase <= 0 || bonos < 0 || deducciones < 0)
            {
                TempData["Error"] = "Complete nombre, cargo y salario base mayor a cero.";
                return RedirectToAction("Panel");
            }

            _context.Empleados.Add(new Empleado
            {
                NombreCompleto = nombreCompleto.Trim(),
                Cargo = cargo.Trim(),
                SalarioBase = salarioBase,
                Bonos = bonos,
                Deducciones = deducciones,
                Activo = true
            });
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Empleado {nombreCompleto.Trim()} registrado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarEmpleado(int id, string nombreCompleto, string cargo, decimal salarioBase, decimal bonos, decimal deducciones)
        {
            TempData["TabActiva"] = "empleados";
            var emp = await _context.Empleados.FindAsync(id);
            if (emp == null || string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(cargo) || salarioBase <= 0)
            {
                TempData["Error"] = "Datos de empleado inválidos.";
                return RedirectToAction("Panel");
            }

            emp.NombreCompleto = nombreCompleto.Trim();
            emp.Cargo = cargo.Trim();
            emp.SalarioBase = salarioBase;
            emp.Bonos = Math.Max(0, bonos);
            emp.Deducciones = Math.Max(0, deducciones);

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Empleado {emp.NombreCompleto} actualizado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarEmpleado(int id)
        {
            TempData["TabActiva"] = "empleados";
            var emp = await _context.Empleados.FindAsync(id);
            if (emp != null)
            {
                emp.Activo = false;
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Empleado {emp.NombreCompleto} dado de baja.";
            }
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 6. CRUD BÁSICO: CLIENTES
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> AgregarCliente(string nombreCompleto, string dui, string telefono, string? correo)
        {
            TempData["TabActiva"] = "clientes";
            if (string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(dui) || !Regex.IsMatch(dui.Trim(), @"^\d{8}-\d$"))
            {
                TempData["Error"] = "Nombre obligatorio y formato de DUI válido (ej. 05487912-3).";
                return RedirectToAction("Panel");
            }
            if (string.IsNullOrWhiteSpace(telefono) || telefono.Trim().Length < 8)
            {
                TempData["Error"] = "Ingrese un número de teléfono válido (ej. 7845-1230).";
                return RedirectToAction("Panel");
            }
            if (await _context.Clientes.AnyAsync(c => c.Activo && c.DUI == dui.Trim()))
            {
                TempData["Error"] = "Ya existe un cliente registrado con ese número de DUI.";
                return RedirectToAction("Panel");
            }

            _context.Clientes.Add(new Cliente
            {
                NombreCompleto = nombreCompleto.Trim(),
                DUI = dui.Trim(),
                Telefono = telefono.Trim(),
                Correo = correo?.Trim(),
                Activo = true
            });
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Cliente {nombreCompleto.Trim()} registrado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarCliente(int id, string nombreCompleto, string dui, string telefono, string? correo)
        {
            TempData["TabActiva"] = "clientes";
            var cli = await _context.Clientes.FindAsync(id);
            if (cli == null || string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(dui) || !Regex.IsMatch(dui.Trim(), @"^\d{8}-\d$"))
            {
                TempData["Error"] = "Verifique el nombre y el formato del DUI (00000000-0).";
                return RedirectToAction("Panel");
            }

            cli.NombreCompleto = nombreCompleto.Trim();
            cli.DUI = dui.Trim();
            cli.Telefono = telefono.Trim();
            cli.Correo = correo?.Trim();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Cliente {cli.NombreCompleto} actualizado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarCliente(int id)
        {
            TempData["TabActiva"] = "clientes";
            var cli = await _context.Clientes.FindAsync(id);
            if (cli != null)
            {
                cli.Activo = false;
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Cliente {cli.NombreCompleto} eliminado.";
            }
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 7. CRUD BÁSICO: PROVEEDORES
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> AgregarProveedor(string nombreEmpresa, string contacto, string nit, string telefono, string? correo)
        {
            TempData["TabActiva"] = "proveedores";
            if (string.IsNullOrWhiteSpace(nombreEmpresa) || string.IsNullOrWhiteSpace(contacto) || string.IsNullOrWhiteSpace(nit) || string.IsNullOrWhiteSpace(telefono))
            {
                TempData["Error"] = "Todos los campos principales del proveedor son obligatorios.";
                return RedirectToAction("Panel");
            }
            if (await _context.Proveedores.AnyAsync(p => p.Activo && p.NIT == nit.Trim()))
            {
                TempData["Error"] = "Ya existe un proveedor con ese NIT.";
                return RedirectToAction("Panel");
            }

            _context.Proveedores.Add(new Proveedor
            {
                NombreEmpresa = nombreEmpresa.Trim(),
                Contacto = contacto.Trim(),
                NIT = nit.Trim(),
                Telefono = telefono.Trim(),
                Correo = correo?.Trim(),
                Activo = true
            });
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Proveedor {nombreEmpresa.Trim()} registrado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarProveedor(int id, string nombreEmpresa, string contacto, string nit, string telefono, string? correo)
        {
            TempData["TabActiva"] = "proveedores";
            var prov = await _context.Proveedores.FindAsync(id);
            if (prov == null || string.IsNullOrWhiteSpace(nombreEmpresa) || string.IsNullOrWhiteSpace(contacto) || string.IsNullOrWhiteSpace(nit))
            {
                TempData["Error"] = "Complete los datos requeridos del proveedor.";
                return RedirectToAction("Panel");
            }

            prov.NombreEmpresa = nombreEmpresa.Trim();
            prov.Contacto = contacto.Trim();
            prov.NIT = nit.Trim();
            prov.Telefono = telefono.Trim();
            prov.Correo = correo?.Trim();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Proveedor {prov.NombreEmpresa} actualizado.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarProveedor(int id)
        {
            TempData["TabActiva"] = "proveedores";
            var prov = await _context.Proveedores.FindAsync(id);
            if (prov != null)
            {
                prov.Activo = false;
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Proveedor {prov.NombreEmpresa} eliminado.";
            }
            return RedirectToAction("Panel");
        }

        // =========================================================
        // 8. CRUD BÁSICO: MARCAS
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> AgregarMarca(string nombre, string paisOrigen, string? descripcion)
        {
            TempData["TabActiva"] = "marcas";
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(paisOrigen))
            {
                TempData["Error"] = "El nombre de la marca y el país de origen son obligatorios.";
                return RedirectToAction("Panel");
            }
            if (await _context.Marcas.AnyAsync(m => m.Activo && m.Nombre.ToLower() == nombre.Trim().ToLower()))
            {
                TempData["Error"] = "Esa marca ya está registrada.";
                return RedirectToAction("Panel");
            }

            _context.Marcas.Add(new Marca
            {
                Nombre = nombre.Trim(),
                PaisOrigen = paisOrigen.Trim(),
                Descripcion = descripcion?.Trim(),
                Activo = true
            });
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Marca {nombre.Trim()} registrada.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EditarMarca(int id, string nombre, string paisOrigen, string? descripcion)
        {
            TempData["TabActiva"] = "marcas";
            var marca = await _context.Marcas.FindAsync(id);
            if (marca == null || string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(paisOrigen))
            {
                TempData["Error"] = "Nombre y país de origen son obligatorios.";
                return RedirectToAction("Panel");
            }

            marca.Nombre = nombre.Trim();
            marca.PaisOrigen = paisOrigen.Trim();
            marca.Descripcion = descripcion?.Trim();

            await _context.SaveChangesAsync();
            TempData["Mensaje"] = $"Marca {marca.Nombre} actualizada.";
            return RedirectToAction("Panel");
        }

        [HttpPost]
        public async Task<IActionResult> EliminarMarca(int id)
        {
            TempData["TabActiva"] = "marcas";
            var marca = await _context.Marcas.FindAsync(id);
            if (marca != null)
            {
                marca.Activo = false;
                await _context.SaveChangesAsync();
                TempData["Mensaje"] = $"Marca {marca.Nombre} eliminada.";
            }
            return RedirectToAction("Panel");
        }
    }
}