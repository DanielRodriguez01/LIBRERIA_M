namespace LIBRERIA_M.Client.Models.Stock
{
    public class ProductoGuardadoResultadoDto
    {
        public int IdProducto { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int StockActual { get; set; }

        public string Movimiento { get; set; } = string.Empty;
        public int UnidadesMovimiento { get; set; }

        public int? IdCompra { get; set; }
        public string? NumeroFactura { get; set; }
        public decimal? TotalCompra { get; set; }
    }
}
