using LIBRERIA_M.Models.Clientes;

namespace LIBRERIA_M.Repositories.Cliente
{
    public interface IClienteRepository
    {
        // 1. Listados y Filtros
        Task<IEnumerable<ClienteDto>> ListarClientes();
        Task<IEnumerable<ClienteDto>> ListarClientesAlDia();
        Task<IEnumerable<ClienteDto>> ListarClientesConDeuda();
        Task<IEnumerable<ClienteDto>> ListarClientesDesactivados();
        Task<IEnumerable<ClienteDto>> BuscarClientes(string? textoBusqueda);
        Task<ClienteDto?> ObtenerPorId(int idCliente);

        // 2. Escritura y Estado
        Task CrearCliente(ClienteDto cliente);
        Task ActualizarCliente(ClienteDto cliente);
        Task DesactivarCliente(int idCliente);
        Task ReactivarCliente(int idCliente);

        // 3. Resumen, Historiales y Pagos
        Task<ClienteResumenDto?> ObtenerResumenCliente(int idCliente);
        Task<IEnumerable<ClienteHistorialCompraDto>> ObtenerHistorialCompras(int idCliente);
        Task<IEnumerable<ClienteHistorialPagoDto>> ObtenerHistorialPagos(int idCliente);
        Task<IEnumerable<ClienteHistorialPedidoDto>> ObtenerHistorialPedidos(int idCliente);
        Task<(bool Exito, string Mensaje)> RegistrarPago(RegistrarPagoClienteDto pagoDto);

        // 4. Notas
        Task<ClienteNotasDto?> ObtenerNotas(int idCliente);
        Task ActualizarNotas(int idCliente, string? notas);
    }
}
