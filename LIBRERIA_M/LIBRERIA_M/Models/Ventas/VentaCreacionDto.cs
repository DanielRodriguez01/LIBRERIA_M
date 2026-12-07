using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Models.Ventas
{
    public class VentaCreacionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un cliente.")]
        public int IdCliente { get; set; }

        // El servidor lo reemplaza SIEMPRE por el usuario del token.
        public int IdUsuario { get; set; }

        public int? IdPedido { get; set; }

        [StringLength(300, ErrorMessage = "Las observaciones no pueden superar los 300 caracteres.")]
        public string? Observaciones { get; set; }

        // Lo cobrado en efectivo y por transferencia, cada uno con su monto.
        [Range(0, 999999999.99, ErrorMessage = "El monto en efectivo no es válido.")]
        public decimal MontoEfectivo { get; set; } = 0;

        [Range(0, 999999999.99, ErrorMessage = "El monto por transferencia no es válido.")]
        public decimal MontoTransferencia { get; set; } = 0;

        // Campos anteriores (un único pago con un único medio). Se mantienen solo para que
        // la pantalla vieja siga funcionando: si no llegan MontoEfectivo ni MontoTransferencia,
        // el controlador los convierte a uno de los dos.
        [Range(0, 999999999.99, ErrorMessage = "El monto pagado no es válido.")]
        public decimal MontoInicialPagado { get; set; } = 0;

        [StringLength(30, ErrorMessage = "El tipo de pago no puede superar los 30 caracteres.")]
        public string TipoPagoInicial { get; set; } = "EFECTIVO";

        [Required(ErrorMessage = "Debe agregar al menos un producto a la venta.")]
        [MinLength(1, ErrorMessage = "Debe agregar al menos un producto a la venta.")]
        public List<DetalleVentaCreacionDto> Detalles { get; set; } = new();
    }
}
