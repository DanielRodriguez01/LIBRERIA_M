using System;
using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Client.Models.Pedidos
{
    public class ActualizarEntregaPedidoDTO
    {
        [Required(ErrorMessage = "La modalidad de entrega es obligatoria.")]
        public string TipoEntrega { get; set; } = "RETIRO";

        [StringLength(250, ErrorMessage = "La dirección de entrega no puede superar los 250 caracteres.")]
        public string? DireccionEntrega { get; set; }

        public TimeSpan? HorarioEntrega { get; set; }
    }
}
