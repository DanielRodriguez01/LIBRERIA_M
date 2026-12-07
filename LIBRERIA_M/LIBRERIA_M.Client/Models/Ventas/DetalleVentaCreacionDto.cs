using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Client.Models.Ventas
{
    public class DetalleVentaCreacionDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "El producto seleccionado no es válido.")]
        public int IdProducto { get; set; }

        [Range(1, 999999, ErrorMessage = "La cantidad de cada producto debe ser mayor a cero.")]
        public int Cantidad { get; set; }

        // Solo para mostrar los importes en la pantalla: el servidor NO usa este valor
        // (el precio de venta lo toma la base de datos).
        [Range(0, 999999999.99, ErrorMessage = "El precio no es válido.")]
        public decimal PrecioUnitario { get; set; }

        // Solo para mostrar los importes en la pantalla: el servidor NO usa este valor
        // (el descuento lo toma la base de datos según el cliente).
        [Range(0, 100, ErrorMessage = "El descuento debe estar entre 0 y 100.")]
        public decimal DescuentoPorcentaje { get; set; }
    }
}
