using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Stock;
using LIBRERIA_M.Repositories.Producto;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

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
        // Alta rápida de producto (la usa Nueva Compra). Siempre con stock 0.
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

        // SOLO DUEÑA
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

        // SOLO DUEÑA
        // Alta o edición desde la pantalla de Stock. Si el stock SUBE, registra una compra
        // PENDIENTE al proveedor elegido, en la misma transacción. Si BAJA, es un ajuste de
        // inventario (sin compra). El usuario sale SIEMPRE del token.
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

        // Los THROW propios de los procedimientos (50000) ya traen un mensaje para la persona.
        // Las claves únicas duplicadas (2627 y 2601) se traducen a un texto claro.
        private static string TraducirErrorSql(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
                return "Ya existe un producto con ese nombre o código.";

            return ex.Message;
        }
    }
}
