using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Models.Pedidos
{
    // Montos que el cliente abona al momento de entregar el pedido
    public class EntregarPedidoDTO
    {
        [Range(0, 999999999.99, ErrorMessage = "El monto en efectivo no puede ser negativo.")]
        public decimal MontoEfectivo { get; set; }

        [Range(0, 999999999.99, ErrorMessage = "El monto por transferencia no puede ser negativo.")]
        public decimal MontoTransferencia { get; set; }

        // Persona que entrega el pedido. Lo completa SIEMPRE el servidor con el usuario
        // del token: lo que mande la pantalla se ignora. No hace falta agregarlo en el Client.
        public int IdUsuario { get; set; }
    }
}
