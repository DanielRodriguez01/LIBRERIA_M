using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Client.Models.Stock
{
    public class ProductoDto
    {
        public int IdProducto { get; set; }

        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "La descripción no puede superar los 300 caracteres.")]
        public string? Descripcion { get; set; }

        // COSTO: lo que le costó a la Dueña cada unidad del producto
        [Required(ErrorMessage = "El precio es obligatorio.")]
        [Range(0, 999999999, ErrorMessage = "Ingrese un precio válido.")]
        public decimal PrecioUnitario { get; set; }

        [Required(ErrorMessage = "El stock actual es obligatorio.")]
        [Range(0, 999999, ErrorMessage = "El Stock Actual debe estar entre 0 y 999999.")]
        public int StockActual { get; set; }

        [Required(ErrorMessage = "El stock mínimo es obligatorio.")]
        [Range(0, 999999, ErrorMessage = "El Stock Mínimo debe estar entre 0 y 999999.")]
        public int StockMinimo { get; set; }

        [Required]
        [Range(0, 999999999, ErrorMessage = "Ingrese un costo promedio válido.")]
        public decimal CostoPromedio { get; set; }

        [Required]
        public string Estado { get; set; } = "Activo";

        public string? Imagen { get; set; }

        // Propiedad calculada unificada: Stock bajo es cuando está por debajo o igual al mínimo
        public bool StockBajo => StockActual <= StockMinimo;

        // PRECIO DE VENTA definido por la Dueña (por defecto el doble del costo, pero lo puede cambiar)
        public decimal? PrecioSugerido { get; set; }

        // PRECIO AL QUE SE VENDE el producto (Ventas y Pedidos):
        // es el Precio Sugerido; si no tiene (vacío o 0), se usa el Precio Unitario.
        // Misma regla que aplican los procedimientos de la base de datos.
        public decimal PrecioVenta =>
            PrecioSugerido.HasValue && PrecioSugerido.Value > 0
                ? PrecioSugerido.Value
                : PrecioUnitario;
    }
}
