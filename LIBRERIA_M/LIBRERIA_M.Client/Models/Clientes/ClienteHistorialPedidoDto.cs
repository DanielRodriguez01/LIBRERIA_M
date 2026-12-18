namespace LIBRERIA_M.Client.Models.Clientes
{
    public class ClienteHistorialPedidoDto
    {
        public int IdPedido { get; set; }
        public string? NumeroPedido { get; set; }
        public DateTime FechaPedido { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string Estado { get; set; } = string.Empty; 
        public string? OrigenPedido { get; set; }
        public decimal Total { get; set; } 
        public int? IdVenta { get; set; } // Solo si el pedido fue entregado
        public string? NumeroFactura { get; set; } 
    }
}
