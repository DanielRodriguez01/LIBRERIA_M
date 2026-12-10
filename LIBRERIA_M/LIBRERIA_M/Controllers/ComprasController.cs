using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Compra;
using LIBRERIA_M.Models.Proveedor;
using LIBRERIA_M.Repositories.Compra;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Controllers
{
    // Compras: SOLO la Dueña. El usuario sale siempre del token.
    [Authorize(Roles = RolesUsuario.Duena)]
    [ApiController]
    [Route("api/[controller]")]
    public class ComprasController : ControllerBase
    {
        private readonly ICompraRepository _compraRepository;

        public ComprasController(ICompraRepository compraRepository)
        {
            _compraRepository = compraRepository;
        }

        [HttpGet]
        public async Task<IActionResult> ListarCompras(
            [FromQuery] string? busqueda, [FromQuery] int? idProveedor,
            [FromQuery] DateTime? fechaDesde, [FromQuery] DateTime? fechaHasta,
            [FromQuery] string? estado)
        {
            return Ok(await _compraRepository.ListarCompras(busqueda, idProveedor, fechaDesde, fechaHasta, estado));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerCompraPorId(int id)
        {
            try
            {
                var compra = await _compraRepository.ObtenerCompraPorId(id);
                if (compra == null) return NotFound(new { mensaje = "Compra no encontrada." });
                return Ok(compra);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CrearCompra([FromBody] CrearCompraDto dto)
        {
            if (dto?.Detalles == null || !dto.Detalles.Any())
                return BadRequest(new { mensaje = "La compra debe incluir al menos un producto." });

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            dto.IdUsuario = idUsuario;

            try
            {
                var compra = await _compraRepository.CrearCompra(dto);
                if (compra == null) return BadRequest(new { mensaje = "No se pudo registrar la compra." });

                return Ok(new { compra.IdCompra, compra.NumeroFactura, mensaje = "Compra registrada exitosamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpPost("pagos")]
        public async Task<IActionResult> RegistrarPago([FromBody] RegistrarPagoProveedorDto dto)
        {
            if (dto == null || dto.Monto <= 0)
                return BadRequest(new { mensaje = "El monto del pago debe ser mayor a cero." });

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            dto.IdUsuario = idUsuario;

            try
            {
                if (!await _compraRepository.RegistrarPago(dto))
                    return BadRequest(new { mensaje = "No se pudo registrar el pago." });

                return Ok(new { mensaje = "Pago registrado correctamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpGet("proveedores")]
        public async Task<IActionResult> ObtenerProveedoresSelector()
        {
            return Ok(await _compraRepository.ObtenerProveedoresSelector());
        }

        private static string TraducirErrorSql(SqlException ex) =>
            ex.Number >= 50000 ? ex.Message : "No se pudo completar la operación. Intentá nuevamente.";
    }
}