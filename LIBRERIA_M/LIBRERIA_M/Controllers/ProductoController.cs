using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Stock;
using LIBRERIA_M.Repositories.Producto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIBRERIA_M.Controllers
{
    // Todo el controlador exige sesión iniciada (Dueña o Empleada).
    // La Empleada solo puede buscar y consultar (CU23 y CU25).
    // Crear, modificar, desactivar y reactivar: solo la Dueña (CU24, CU26 y CU27).
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProductoController : ControllerBase
    {
        private readonly IProductoRepository _productoRepository;

        public ProductoController(IProductoRepository productoRepository)
        {
            _productoRepository = productoRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var productos = await _productoRepository.ListarProductos();

            return Ok(productos);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Obtener(int id)
        {
            var producto = await _productoRepository.ObtenerProductoPorId(id);

            if (producto == null)
                return NotFound();

            return Ok(producto);
        }

        // SOLO DUEÑA
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ProductoDto producto)
        {
            try
            {
                await _productoRepository.CrearProducto(producto);

                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.ToString());
            }
        }

        // SOLO DUEÑA
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut]
        public async Task<IActionResult> Actualizar([FromBody] ProductoDto producto)
        {
            await _productoRepository.ActualizarProducto(producto);

            return Ok();
        }

        // SOLO DUEÑA
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            await _productoRepository.DesactivarProducto(id);

            return Ok();
        }

        // SOLO DUEÑA
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("reactivar/{id}")]
        public async Task<IActionResult> Reactivar(int id)
        {
            await _productoRepository.ReactivarProducto(id);

            return Ok();
        }
    }
}
