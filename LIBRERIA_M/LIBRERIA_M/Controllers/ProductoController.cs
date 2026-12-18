using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Stock;
using LIBRERIA_M.Repositories.Producto;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Controllers
{
    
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

        
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ProductoDto producto)
        {
            try
            {
                await _productoRepository.CrearProducto(producto);

                return Ok();
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
            catch (Exception)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error inesperado al guardar el producto." });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut]
        public async Task<IActionResult> Actualizar([FromBody] ProductoDto producto)
        {
            try
            {
                await _productoRepository.ActualizarProducto(producto);

                return Ok();
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
            catch (Exception)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error inesperado al guardar el producto." });
            }
        }

        
        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPost("guardar-con-compra")]
        public async Task<IActionResult> GuardarConCompra([FromBody] GuardarProductoConCompraDto dto)
        {
            if (dto == null)
                return BadRequest(new { mensaje = "Los datos del producto son obligatorios." });

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            try
            {
                var resultado = await _productoRepository.GuardarProductoConCompra(dto, idUsuario);

                if (resultado == null)
                    return BadRequest(new { mensaje = "No se pudo guardar el producto." });

                return Ok(resultado);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
            catch (Exception)
            {
                return StatusCode(500, new { mensaje = "Ocurrió un error inesperado al guardar el producto." });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            await _productoRepository.DesactivarProducto(id);

            return Ok();
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("reactivar/{id}")]
        public async Task<IActionResult> Reactivar(int id)
        {
            await _productoRepository.ReactivarProducto(id);

            return Ok();
        }

        
        private static string TraducirErrorSql(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
                return "Ya existe un producto con ese nombre o código.";

            return ex.Message;
        }
    }
}
