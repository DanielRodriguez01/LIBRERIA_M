using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Models.Clientes;
using LIBRERIA_M.Repositories.Cliente;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Controllers
{
    
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ClientesController : ControllerBase
    {
        private readonly IClienteRepository _clienteRepository;

        public ClientesController(IClienteRepository clienteRepository)
        {
            _clienteRepository = clienteRepository;
        }

       

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var clientes = await _clienteRepository.ListarClientes();
            return Ok(clientes);
        }

        /// Obtiene los clientes que no poseen deudas.
        [HttpGet("al-dia")]
        public async Task<IActionResult> ListarAlDia()
        {
            var clientes = await _clienteRepository.ListarClientesAlDia();
            return Ok(clientes);
        }

        /// Obtiene los clientes con deudas pendientes.
        [HttpGet("con-deuda")]
        public async Task<IActionResult> ListarConDeuda()
        {
            var clientes = await _clienteRepository.ListarClientesConDeuda();
            return Ok(clientes);
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpGet("desactivados")]
        public async Task<IActionResult> ListarDesactivados()
        {
            try
            {
                var clientes = await _clienteRepository.ListarClientesDesactivados();
                return Ok(clientes);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpGet("buscar")]
        public async Task<IActionResult> Buscar([FromQuery] string? texto)
        {
            var clientes = await _clienteRepository.BuscarClientes(texto);
            return Ok(clientes);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var cliente = await _clienteRepository.ObtenerPorId(id);
            if (cliente == null)
            {
                return NotFound(new { mensaje = "Cliente no encontrado." });
            }
            return Ok(cliente);
        }

  

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ClienteDto cliente)
        {
            try
            {
                await _clienteRepository.CrearCliente(cliente);
                return Ok(new { mensaje = "Cliente creado exitosamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ClienteDto cliente)
        {
            if (id != cliente.IdCliente)
            {
                return BadRequest(new { mensaje = "El ID del cliente no coincide con la URL." });
            }

            try
            {
                await _clienteRepository.ActualizarCliente(cliente);
                return Ok(new { mensaje = "Cliente actualizado exitosamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            try
            {
                await _clienteRepository.DesactivarCliente(id);
                return Ok(new { mensaje = "Cliente desactivado correctamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPatch("{id:int}/reactivar")]
        public async Task<IActionResult> Reactivar(int id)
        {
            try
            {
                await _clienteRepository.ReactivarCliente(id);
                return Ok(new { mensaje = "Cliente reactivado correctamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        

        [HttpGet("{id:int}/resumen")]
        public async Task<IActionResult> ObtenerResumen(int id)
        {
            var resumen = await _clienteRepository.ObtenerResumenCliente(id);
            if (resumen == null)
            {
                return NotFound(new { mensaje = "Resumen de cliente no encontrado." });
            }
            return Ok(resumen);
        }

        [HttpGet("{id:int}/compras")]
        public async Task<IActionResult> ObtenerHistorialCompras(int id)
        {
            var compras = await _clienteRepository.ObtenerHistorialCompras(id);
            return Ok(compras);
        }

        [HttpGet("{id:int}/pagos")]
        public async Task<IActionResult> ObtenerHistorialPagos(int id)
        {
            var pagos = await _clienteRepository.ObtenerHistorialPagos(id);
            return Ok(pagos);
        }

        [HttpGet("{id:int}/pedidos")]
        public async Task<IActionResult> ObtenerHistorialPedidos(int id)
        {
            try
            {
                var pedidos = await _clienteRepository.ObtenerHistorialPedidos(id);
                return Ok(pedidos);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [HttpPost("{id:int}/pagos")]
        public async Task<IActionResult> RegistrarPago(int id, [FromBody] RegistrarPagoClienteDto pagoDto)
        {
            if (id != pagoDto.IdCliente)
            {
                return BadRequest(new { mensaje = "El ID del cliente no coincide con el cuerpo del pago." });
            }

            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario <= 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });
            }

            pagoDto.IdUsuario = idUsuario;

            try
            {
                var (exito, mensaje) = await _clienteRepository.RegistrarPago(pagoDto);
                if (exito)
                {
                    return Ok(new { mensaje });
                }
                return BadRequest(new { mensaje });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        

        [HttpGet("{id:int}/notas")]
        public async Task<IActionResult> ObtenerNotas(int id)
        {
            try
            {
                var notas = await _clienteRepository.ObtenerNotas(id);
                if (notas == null)
                {
                    return NotFound(new { mensaje = "Cliente no encontrado." });
                }
                return Ok(notas);
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

        [Authorize(Roles = RolesUsuario.Duena)]
        [HttpPut("{id:int}/notas")]
        public async Task<IActionResult> ActualizarNotas(int id, [FromBody] ClienteNotasDto notasDto)
        {
            if (id != notasDto.IdCliente)
            {
                return BadRequest(new { mensaje = "El ID del cliente no coincide con el cuerpo de la solicitud." });
            }

            try
            {
                await _clienteRepository.ActualizarNotas(id, notasDto.Notas);
                return Ok(new { mensaje = "Notas guardadas correctamente." });
            }
            catch (SqlException ex)
            {
                return BadRequest(new { mensaje = TraducirErrorSql(ex) });
            }
        }

     
        
        private static string TraducirErrorSql(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
            {
                return "Ya existe un cliente con ese DNI.";
            }

            return ex.Number >= 50000
                ? ex.Message
                : "No se pudo completar la operación. Intentá nuevamente.";
        }
    }
}
