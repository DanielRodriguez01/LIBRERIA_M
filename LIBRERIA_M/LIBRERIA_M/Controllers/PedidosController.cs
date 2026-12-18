using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Pedidos;
using LIBRERIA_M.Repositories.Pedido;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LIBRERIA_M.Controllers
{
    
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PedidosController : ControllerBase
    {
        private readonly IPedidoRepository _pedidoRepository;

        public PedidosController(IPedidoRepository pedidoRepository)
        {
            _pedidoRepository = pedidoRepository;
        }

        
        private static string? ValidarEntrega(string? tipoEntrega, string? direccionEntrega, TimeSpan? horarioEntrega)
        {
            var tipo = (tipoEntrega ?? "RETIRO").Trim().ToUpperInvariant();

            if (tipo != "RETIRO" && tipo != "ENVIO")
                return "La modalidad de entrega no es válida.";

            if (tipo == "ENVIO")
            {
                if (string.IsNullOrWhiteSpace(direccionEntrega))
                    return "Para enviar el pedido debe escribir la dirección de entrega.";

                if (horarioEntrega == null)
                    return "Para enviar el pedido debe indicar el horario de entrega.";
            }

            return null;
        }

        

        [HttpGet]
        public async Task<IActionResult> ListarPedidos(
            [FromQuery] string? estado,
            [FromQuery] DateTime? fechaDesde,
            [FromQuery] DateTime? fechaHasta,
            [FromQuery] string? buscar)
        {
            var pedidos = await _pedidoRepository.ListarPedidos(estado, fechaDesde, fechaHasta, buscar);
            return Ok(pedidos);
        }

        [HttpGet("pendientes-panel")]
        public async Task<IActionResult> ListarPedidosPendientesPanel([FromQuery] int cantidad = 10)
        {
            var pedidos = await _pedidoRepository.ListarPedidosPendientesPanel(cantidad);
            return Ok(pedidos);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var pedido = await _pedidoRepository.ObtenerPorId(id);
            if (pedido == null)
                return NotFound("Pedido no encontrado.");

            return Ok(pedido);
        }

        [HttpGet("{id:int}/detalle")]
        public async Task<IActionResult> ListarDetallePedido(int id)
        {
            var detalle = await _pedidoRepository.ListarDetallePedido(id);
            return Ok(detalle);
        }

        [HttpGet("{id:int}/historial")]
        public async Task<IActionResult> ListarHistorialPedido(int id)
        {
            var historial = await _pedidoRepository.ListarHistorialPedido(id);
            return Ok(historial);
        }

        

        [HttpPost]
        public async Task<IActionResult> InsertarPedido([FromBody] CrearPedidoDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            dto.IdUsuario = idUsuario;

            var errorEntrega = ValidarEntrega(dto.TipoEntrega, dto.DireccionEntrega, dto.HorarioEntrega);
            if (errorEntrega != null)
                return BadRequest(errorEntrega);

            try
            {
                var idGenerado = await _pedidoRepository.InsertarPedido(dto);
                return Ok(new { IdPedido = idGenerado, Mensaje = "Pedido creado exitosamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("detalle")]
        public async Task<IActionResult> InsertarDetallePedido([FromBody] AgregarDetallePedidoDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                await _pedidoRepository.InsertarDetallePedido(dto);
                return Ok(new { Mensaje = "Producto agregado al detalle correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut]
        public async Task<IActionResult> ActualizarPedido([FromBody] ActualizarPedidoDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                await _pedidoRepository.ActualizarPedido(dto);
                return Ok(new { Mensaje = "Pedido actualizado exitosamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id:int}/entrega")]
        public async Task<IActionResult> ActualizarEntregaPedido(int id, [FromBody] ActualizarEntregaPedidoDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var errorEntrega = ValidarEntrega(dto.TipoEntrega, dto.DireccionEntrega, dto.HorarioEntrega);
            if (errorEntrega != null)
                return BadRequest(errorEntrega);

            try
            {
                await _pedidoRepository.ActualizarEntregaPedido(id, dto);
                return Ok(new { Mensaje = "Modalidad de entrega actualizada correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("detalle/{idDetallePedido:int}")]
        public async Task<IActionResult> EliminarDetallePedido(int idDetallePedido)
        {
            try
            {
                await _pedidoRepository.EliminarDetallePedido(idDetallePedido);
                return Ok(new { Mensaje = "Detalle eliminado correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

      

        [HttpPut("{id:int}/terminar")]
        public async Task<IActionResult> TerminarPedido(int id)
        {
            try
            {
                await _pedidoRepository.TerminarPedido(id);
                return Ok(new { Mensaje = "Pedido marcado como Finalizado/Terminado." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id:int}/entregar")]
        public async Task<IActionResult> EntregarPedido(int id, [FromBody] EntregarPedidoDTO dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });

            dto.IdUsuario = idUsuario;

            try
            {
                var resultado = await _pedidoRepository.EntregarPedido(id, dto);
                return Ok(resultado ?? new ResultadoEntregaPedidoDTO { IdPedido = id, Estado = "Entregado" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { mensaje = ex.Message });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("{id:int}/cancelar")]
        public async Task<IActionResult> CancelarPedido(int id)
        {
            try
            {
                await _pedidoRepository.CancelarPedido(id);
                return Ok(new { Mensaje = "Pedido cancelado correctamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
