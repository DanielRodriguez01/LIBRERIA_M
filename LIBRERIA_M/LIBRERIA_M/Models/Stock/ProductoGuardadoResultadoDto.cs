namespace LIBRERIA_M.Models.Stock
{
    // Respuesta de sp_GuardarProductoConCompra.
    // Los nombres coinciden EXACTAMENTE con las columnas que devuelve el procedimiento.
    public class ProductoGuardadoResultadoDto
    {
        public int IdProducto { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int StockActual { get; set; }

        // COMPRA (el stock subió), AJUSTE (el stock bajó) o SIN_CAMBIO
        public string Movimiento { get; set; } = string.Empty;
        public int UnidadesMovimiento { get; set; }

        // Solo si hubo compra
        public int? IdCompra { get; set; }
        public string? NumeroFactura { get; set; }
        public decimal? TotalCompra { get; set; }
    }
}
