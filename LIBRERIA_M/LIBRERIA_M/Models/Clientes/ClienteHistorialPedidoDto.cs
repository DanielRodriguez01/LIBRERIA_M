namespace LIBRERIA_M.Models.Clientes
{
    public class ClienteHistorialPedidoDto
    {
        public int IdPedido { get; set; }
        public string? NumeroPedido { get; set; }
        public DateTime FechaPedido { get; set; }
        public DateTime? FechaEntrega { get; set; }
        public string Estado { get; set; } = string.Empty; // 'Pendiente', 'Terminado', 'Entregado', 'Cancelado'
        public string? OrigenPedido { get; set; }
        public decimal Total { get; set; } // Sale de fn_TotalPedido (con descuento)
        public int? IdVenta { get; set; } // Solo si el pedido fue entregado
        public string? NumeroFactura { get; set; } // Comprobante de la venta generada al entregar
    }
}
