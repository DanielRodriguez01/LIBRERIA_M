using System.Data;
using Dapper;
using LIBRERIA_M.Data;
using LIBRERIA_M.Models.Clientes;

namespace LIBRERIA_M.Repositories.Cliente
{
    public class ClienteRepository : IClienteRepository
    {
        private readonly SqlConnectionFactory _connectionFactory;

        public ClienteRepository(SqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }


        public async Task<IEnumerable<ClienteDto>> ListarClientes()
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteDto>(
                "sp_ListarClientes",
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteDto>> ListarClientesAlDia()
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteDto>(
                "sp_ListarClientesAlDia",
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteDto>> ListarClientesConDeuda()
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteDto>(
                "sp_ListarClientesConDeuda",
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteDto>> ListarClientesDesactivados()
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteDto>(
                "sp_ListarClientesDesactivados",
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteDto>> BuscarClientes(string? textoBusqueda)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteDto>(
                "sp_BuscarClientes",
                new { TextoBusqueda = textoBusqueda },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ClienteDto?> ObtenerPorId(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            const string sql = @"
                SELECT IdCliente, Nombre, Apellido, DNI, Telefono, Direccion, Email, TipoCliente, PorcentajeDescuento, Estado, FechaAlta 
                FROM Cliente WITH (NOLOCK) 
                WHERE IdCliente = @IdCliente;";

            return await connection.QueryFirstOrDefaultAsync<ClienteDto>(
                sql,
                new { IdCliente = idCliente });
        }


        public async Task CrearCliente(ClienteDto cliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_InsertarCliente",
                new
                {
                    cliente.Nombre,
                    cliente.Apellido,
                    cliente.DNI,
                    cliente.Telefono,
                    cliente.Direccion,
                    cliente.Email,
                    cliente.TipoCliente,
                    cliente.PorcentajeDescuento
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ActualizarCliente(ClienteDto cliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_ActualizarCliente",
                new
                {
                    cliente.IdCliente,
                    cliente.Nombre,
                    cliente.Apellido,
                    cliente.DNI,
                    cliente.Telefono,
                    cliente.Direccion,
                    cliente.Email,
                    cliente.TipoCliente,
                    cliente.PorcentajeDescuento
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task DesactivarCliente(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_DesactivarCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ReactivarCliente(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_ReactivarCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }


        public async Task<ClienteResumenDto?> ObtenerResumenCliente(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<ClienteResumenDto>(
                "sp_ResumenCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteHistorialCompraDto>> ObtenerHistorialCompras(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteHistorialCompraDto>(
                "sp_HistorialComprasCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteHistorialPagoDto>> ObtenerHistorialPagos(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteHistorialPagoDto>(
                "sp_HistorialPagosCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ClienteHistorialPedidoDto>> ObtenerHistorialPedidos(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryAsync<ClienteHistorialPedidoDto>(
                "sp_HistorialPedidosCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(bool Exito, string Mensaje)> RegistrarPago(RegistrarPagoClienteDto pagoDto)
        {
            using var connection = _connectionFactory.CreateConnection();

            var resultado = await connection.QueryFirstOrDefaultAsync<dynamic>(
                "sp_RegistrarPagoVenta",
                new
                {
                    pagoDto.IdCliente,
                    pagoDto.Monto,
                    pagoDto.TipoPago,
                    pagoDto.Observaciones,
                    pagoDto.IdUsuario,
                    pagoDto.FechaPago,
                    pagoDto.IdVenta
                },
                commandType: CommandType.StoredProcedure);

            if (resultado != null)
            {
                
                object? valorExito = resultado.Exito;
                bool exito = valorExito != null && Convert.ToBoolean(valorExito);
                string mensaje = (string)(resultado.Mensaje ?? string.Empty);
                return (exito, mensaje);
            }

            return (false, "Error no especificado al registrar el pago.");
        }

       
        public async Task<ClienteNotasDto?> ObtenerNotas(int idCliente)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<ClienteNotasDto>(
                "sp_ObtenerNotasCliente",
                new { IdCliente = idCliente },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ActualizarNotas(int idCliente, string? notas)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_ActualizarNotasCliente",
                new { IdCliente = idCliente, Notas = notas },
                commandType: CommandType.StoredProcedure);
        }
    }
}
