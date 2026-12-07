using System.ComponentModel.DataAnnotations;

namespace LIBRERIA_M.Models.Stock
{
    // Lo que manda la pantalla de Stock (Nuevo producto / Editar producto) al guardar.
    // El usuario NO viaja acá: la API lo toma del token.
    public class GuardarProductoConCompraDto
    {
        // Sin valor o 0 = alta de producto. Con Id = edición.
        public int? IdProducto { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los 150 caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "La descripción no puede superar los 300 caracteres.")]
        public string? Descripcion { get; set; }

        // "Precio Unitario" del formulario: es el costo de cada unidad (se usa como costo de la compra).
        [Range(0, 999999999, ErrorMessage = "Ingrese un precio válido.")]
        public decimal PrecioUnitario { get; set; }

        // Stock que quedó escrito en el formulario.
        [Range(0, 999999, ErrorMessage = "El Stock Actual debe estar entre 0 y 999999.")]
        public int StockActual { get; set; }

        // Stock que tenía el producto cuando se abrió el formulario (en el alta es 0).
        [Range(0, 999999, ErrorMessage = "El stock original no es válido.")]
        public int StockOriginal { get; set; }

        [Range(0, 999999, ErrorMessage = "El Stock Mínimo debe estar entre 0 y 999999.")]
        public int StockMinimo { get; set; }

        public string? Imagen { get; set; }

        [Range(0, 999999999, ErrorMessage = "Ingrese un precio sugerido válido.")]
        public decimal? PrecioSugerido { get; set; }

        // Obligatorio solo cuando el stock aumenta (lo valida el procedimiento).
        public int? IdProveedor { get; set; }
    }
}
