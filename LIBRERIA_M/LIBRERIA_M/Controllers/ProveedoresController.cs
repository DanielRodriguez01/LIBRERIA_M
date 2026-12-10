using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Proveedor;
using LIBRERIA_M.Repositories.Proveedor;
using LIBRERIA_M.Seguridad;

namespace LIBRERIA_M.Controllers
{
    // La Empleada solo busca y consulta. El resto es de la Dueña. El usuario sale del token.
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProveedoresController : ControllerBase
    {
        private readonly IProveedorRepository _proveedorRepository;

        public ProveedoresController(IProveedorRepository proveedorRepository)
        {
            _proveedorRepository = proveedorRepository;
        }

        [HttpGet]
        public async Task<IActionResult> ListarProveedores([FromQuery] bool soloActivos = true)
        {
            return Ok(await _proveedorRepository.ListarProveedores(soloActivos));
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> BuscarProveedores([FromQuery] string? termino, [FromQuery] bool soloActivos = true)
        {
            return Ok(await _proveedorRepository.BuscarProveedores(termino, soloActivos));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerProveedorPorId(int id)
        {
            var proveedor = await _proveedorRepository.ObtenerProveedorPorId(id);
            if (proveedor == null) return NotFound(new { mensaje = "No se encontró el proveedor." });
            return Ok(proveedor);
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost]
        public Task<IActionResult> CrearProveedor([FromBody] CrearProveedorDto dto) => Ejecutar(async () =>
        {
            var nuevoId = await _proveedorRepository.CrearProveedor(dto);
            return CreatedAtAction(nameof(ObtenerProveedorPorId), new { id = nuevoId }, nuevoId);
        });

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("{id:int}")]
        public Task<IActionResult> ActualizarProveedor(int id, [FromBody] ActualizarProveedorDto dto) => Ejecutar(async () =>
        {
            if (id != dto.IdProveedor)
                return BadRequest(new { mensaje = "Los datos enviados no coinciden con el proveedor." });

            if (!await _proveedorRepository.ActualizarProveedor(dto))
                return NotFound(new { mensaje = "No se pudo actualizar el proveedor." });

            return NoContent();
        });

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPatch("{id:int}/desactivar")]
        public Task<IActionResult> DesactivarProveedor(int id) => Ejecutar(async () =>
            await _proveedorRepository.DesactivarProveedor(id)
                ? NoContent()
                : NotFound(new { mensaje = "No se pudo desactivar el proveedor." }));

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPatch("{id:int}/activar")]
        public Task<IActionResult> ActivarProveedor(int id) => Ejecutar(async () =>
            await _proveedorRepository.ActivarProveedor(id)
                ? NoContent()
                : NotFound(new { mensaje = "No se pudo activar el proveedor." }));

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/resumen")]
        public async Task<IActionResult> ObtenerResumenProveedor(int id)
        {
            var resumen = await _proveedorRepository.ObtenerResumenProveedor(id);
            if (resumen == null) return NotFound(new { mensaje = "No se encontró información del proveedor." });
            return Ok(resumen);
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/compras")]
        public async Task<IActionResult> ObtenerHistorialComprasProveedor(int id)
        {
            return Ok(await _proveedorRepository.ObtenerHistorialComprasProveedor(id));
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/pagos")]
        public async Task<IActionResult> ObtenerHistorialPagosProveedor(int id)
        {
            return Ok(await _proveedorRepository.ObtenerHistorialPagosProveedor(id));
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost("pagos")]
        public Task<IActionResult> RegistrarPagoProveedor([FromBody] RegistrarPagoProveedorDto dto) => Ejecutar(async () =>
        {
            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            dto.IdUsuario = idUsuario;

            if (!await _proveedorRepository.RegistrarPagoProveedor(dto))
                return BadRequest(new { mensaje = "No se pudo registrar el pago al proveedor." });

            return Ok(new { mensaje = "Pago registrado correctamente." });
        });

        // Nunca se devuelven trazas técnicas al navegador
        private async Task<IActionResult> Ejecutar(Func<Task<IActionResult>> accion)
        {
            try
            {
                return await accion();
            }
            catch (SqlException ex)
            {
                var mensaje = ex.Number >= 50000 ? ex.Message
                    : ex.Number is 2627 or 2601 ? "Ya existe un proveedor registrado con ese CUIT."
                    : "No se pudo completar la operación. Intentá nuevamente.";

                return BadRequest(new { mensaje });
            }
        }
    }
}