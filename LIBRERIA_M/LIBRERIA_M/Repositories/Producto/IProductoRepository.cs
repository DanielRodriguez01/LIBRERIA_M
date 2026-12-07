using LIBRERIA_M.Models.Stock;

namespace LIBRERIA_M.Repositories.Producto
{
    public interface IProductoRepository
    {
        Task<IEnumerable<ProductoDto>> ListarProductos();

        Task<ProductoDto?> ObtenerProductoPorId(int idProducto);

        Task CrearProducto(ProductoDto producto);

        Task ActualizarProducto(ProductoDto producto);

        Task DesactivarProducto(int idProducto);

        Task ReactivarProducto(int idProducto);

        // Guarda el producto (alta o edición) y, si el stock sube, registra la compra
        // PENDIENTE al proveedor, todo en una sola transacción.
        Task<ProductoGuardadoResultadoDto?> GuardarProductoConCompra(GuardarProductoConCompraDto dto, int idUsuario);
    }
}
