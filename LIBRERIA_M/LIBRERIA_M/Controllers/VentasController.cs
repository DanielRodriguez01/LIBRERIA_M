using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using LIBRERIA_M.Models.Ventas;
using LIBRERIA_M.Repositories.Ventas;
using LIBRERIA_M.Seguridad;

namespace LIBRERIA_M.Controllers
{
    // Ventas: acceso completo para Dueña y Empleada (CU33 a CU39). Solo se exige sesión iniciada.
    // El usuario que registra cada venta o pago se toma SIEMPRE del token (RNF12).
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class VentasController : ControllerBase
    {
        private readonly IVentaRepository _ventaRepository;

        public VentasController(IVentaRepository ventaRepository)
        {
            _ventaRepository = ventaRepository;
        }

        [HttpGet]
        public async Task<IActionResult> ListarVentas(
            [FromQuery] string? buscar,
            [FromQuery] DateTime? fechaInicio,
            [FromQuery] DateTime? fechaFin,
            [FromQuery] string? estado)
        {
            try
            {
                var ventas = await _ventaRepository.ListarVentas(buscar, fechaInicio, fechaFin, estado);
                return Ok(ventas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error al consultar las ventas.", detalle = ex.Message });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerVentaPorId(int id)
        {
            try
            {
                var venta = await _ventaRepository.ObtenerVentaPorId(id);

                if (venta == null)
                    return NotFound(new { mensaje = $"No se encontró la venta con ID {id}." });

                return Ok(venta);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error al obtener la venta.", detalle = ex.Message });
            }
        }

        [HttpGet("{id:int}/pagos")]
        public async Task<IActionResult> ListarPagosVenta(int id)
        {
            try
            {
                var pagos = await _ventaRepository.ListarPagosVenta(id);
                return Ok(pagos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error al obtener los pagos de la venta.", detalle = ex.Message });
            }
        }

        [HttpGet("siguiente-numero")]
        public async Task<IActionResult> GenerarNumeroFactura()
        {
            try
            {
                var numeroFactura = await _ventaRepository.GenerarNumeroFacturaVenta();
                return Ok(numeroFactura);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error al generar el correlativo de factura.", detalle = ex.Message });
            }
        }

        // Crea la venta COMPLETA en una sola operación (todo o nada):
        // cabecera, productos, descuento de stock, pagos (efectivo y transferencia por separado) y totales.
        // El precio de venta y el descuento los calcula la base de datos; lo que mande la pantalla se ignora.
        [HttpPost]
        public async Task<IActionResult> CrearVenta([FromBody] VentaCreacionDto ventaDto)
        {
            if (ventaDto == null || ventaDto.Detalles == null || !ventaDto.Detalles.Any())
                return BadRequest(new { mensaje = "Debe agregar al menos un producto a la venta." });

            // El usuario sale del token; lo que mande la pantalla se ignora.
            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            ventaDto.IdUsuario = idUsuario;

            // Compatibilidad con la pantalla anterior: mandaba un único pago con un único medio.
            // Si no llegan los montos separados, se convierte ese pago a efectivo o transferencia.
            if (ventaDto.MontoEfectivo == 0 && ventaDto.MontoTransferencia == 0 && ventaDto.MontoInicialPagado > 0)
            {
                var medio = (ventaDto.TipoPagoInicial ?? string.Empty).ToUpperInvariant();

                if (medio.Contains("TRANSF"))
                    ventaDto.MontoTransferencia = ventaDto.MontoInicialPagado;
                else
                    ventaDto.MontoEfectivo = ventaDto.MontoInicialPagado;
            }

            try
            {
                var idVenta = await _ventaRepository.CrearVentaCompleta(ventaDto);

                if (idVenta <= 0)
                    return BadRequest(new { mensaje = "No se pudo generar la venta." });

                var ventaCreada = await _ventaRepository.ObtenerVentaPorId(idVenta);
                return CreatedAtAction(nameof(ObtenerVentaPorId), new { id = idVenta }, ventaCreada);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
            catch (Exception)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error inesperado al registrar la venta." });
            }
        }

        [HttpPost("pago")]
        public async Task<IActionResult> RegistrarPago([FromBody] PagoVentaCreacionDto pagoDto)
        {
            if (pagoDto == null || pagoDto.Monto <= 0)
                return BadRequest(new { mensaje = "El monto del pago debe ser mayor a cero." });

            // El usuario sale del token; lo que mande la pantalla se ignora.
            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            pagoDto.IdUsuario = idUsuario;

            try
            {
                // Si el IdCliente no vino desde el frontend, obtenemos la venta para extraer su IdCliente
                if (!pagoDto.IdCliente.HasValue || pagoDto.IdCliente.Value <= 0)
                {
                    var ventaExistente = await _ventaRepository.ObtenerVentaPorId(pagoDto.IdVenta);
                    if (ventaExistente != null)
                    {
                        pagoDto.IdCliente = ventaExistente.IdCliente;
                    }
                }

                var resultado = await _ventaRepository.RegistrarPagoVenta(pagoDto);
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        // Los THROW propios de los procedimientos (número 50000 o mayor) ya traen un mensaje pensado
        // para la persona. Cualquier otro error de SQL es técnico y no se muestra tal cual.
        private static string TraducirErrorSql(SqlException ex)
        {
            if (ex.Number >= 50000)
                return ex.Message;

            return "No se pudo registrar la venta. Si el problema continúa, avisá al administrador.";
        }
    }
}
