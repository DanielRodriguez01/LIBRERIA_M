using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Proveedor;
using LIBRERIA_M.Repositories.Proveedor;
using LIBRERIA_M.Seguridad;

namespace LIBRERIA_M.Controllers
{
    // Todo el controlador exige sesión iniciada.
    // La Empleada solo puede buscar/filtrar proveedores y consultar sus datos (CU16 y CU17).
    // Cuenta corriente, alta, modificación, activar/desactivar y pagos: solo la Dueña (CU18 a CU22).
    // El usuario que registra cada pago se toma SIEMPRE del token (RNF12).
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

        // GET: api/proveedores?soloActivos=true
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProveedorDto>>> ListarProveedores([FromQuery] bool soloActivos = true)
        {
            var proveedores = await _proveedorRepository.ListarProveedores(soloActivos);
            return Ok(proveedores);
        }

        // GET: api/proveedores/buscar?termino=abc&soloActivos=true
        [HttpGet("buscar")]
        public async Task<ActionResult<IEnumerable<ProveedorDto>>> BuscarProveedores([FromQuery] string? termino, [FromQuery] bool soloActivos = true)
        {
            var proveedores = await _proveedorRepository.BuscarProveedores(termino, soloActivos);
            return Ok(proveedores);
        }

        // GET: api/proveedores/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<ProveedorDto>> ObtenerProveedorPorId(int id)
        {
            var proveedor = await _proveedorRepository.ObtenerProveedorPorId(id);
            if (proveedor == null)
            {
                return NotFound(new { mensaje = $"No se encontró el proveedor con ID {id}." });
            }
            return Ok(proveedor);
        }

        // POST: api/proveedores   (SOLO DUEÑA)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost]
        public async Task<ActionResult<int>> CrearProveedor([FromBody] CrearProveedorDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var nuevoId = await _proveedorRepository.CrearProveedor(dto);
            return CreatedAtAction(nameof(ObtenerProveedorPorId), new { id = nuevoId }, nuevoId);
        }

        // PUT: api/proveedores/5   (SOLO DUEÑA)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> ActualizarProveedor(int id, [FromBody] ActualizarProveedorDto dto)
        {
            if (id != dto.IdProveedor)
            {
                return BadRequest(new { mensaje = "El ID de la URL no coincide con el objeto enviado." });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var exito = await _proveedorRepository.ActualizarProveedor(dto);
            if (!exito)
            {
                return NotFound(new { mensaje = "No se pudo actualizar el proveedor." });
            }

            return NoContent();
        }

        // PATCH: api/proveedores/5/desactivar   (SOLO DUEÑA)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> DesactivarProveedor(int id)
        {
            var exito = await _proveedorRepository.DesactivarProveedor(id);
            if (!exito)
            {
                return NotFound(new { mensaje = "No se pudo desactivar el proveedor." });
            }

            return NoContent();
        }

        // PATCH: api/proveedores/5/activar   (SOLO DUEÑA)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPatch("{id:int}/activar")]
        public async Task<IActionResult> ActivarProveedor(int id)
        {
            var exito = await _proveedorRepository.ActivarProveedor(id);
            if (!exito)
            {
                return NotFound(new { mensaje = "No se pudo activar el proveedor." });
            }

            return NoContent();
        }

        // GET: api/proveedores/5/resumen   (SOLO DUEÑA: cuenta corriente)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/resumen")]
        public async Task<ActionResult<ProveedorResumenDto>> ObtenerResumenProveedor(int id)
        {
            var resumen = await _proveedorRepository.ObtenerResumenProveedor(id);
            if (resumen == null)
            {
                return NotFound(new { mensaje = $"No se encontró información del proveedor con ID {id}." });
            }
            return Ok(resumen);
        }

        // GET: api/proveedores/5/compras   (SOLO DUEÑA: cuenta corriente)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/compras")]
        public async Task<ActionResult<IEnumerable<ProveedorHistorialCompraDto>>> ObtenerHistorialComprasProveedor(int id)
        {
            var compras = await _proveedorRepository.ObtenerHistorialComprasProveedor(id);
            return Ok(compras);
        }

        // GET: api/proveedores/5/pagos   (SOLO DUEÑA: cuenta corriente)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("{id:int}/pagos")]
        public async Task<ActionResult<IEnumerable<ProveedorHistorialPagoDto>>> ObtenerHistorialPagosProveedor(int id)
        {
            var pagos = await _proveedorRepository.ObtenerHistorialPagosProveedor(id);
            return Ok(pagos);
        }

        // POST: api/proveedores/pagos   (SOLO DUEÑA)
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost("pagos")]
        public async Task<IActionResult> RegistrarPagoProveedor([FromBody] RegistrarPagoProveedorDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // El usuario sale del token; lo que mande la pantalla se ignora.
            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });
            }

            dto.IdUsuario = idUsuario;

            var exito = await _proveedorRepository.RegistrarPagoProveedor(dto);
            if (!exito)
            {
                return BadRequest(new { mensaje = "No se pudo registrar el pago al proveedor." });
            }

            return Ok(new { mensaje = "Pago registrado correctamente." });
        }
    }
}
