using System.Net.Http.Json;
using System.Text.Json;
using LIBRERIA_M.Client.Models.Compra;
using LIBRERIA_M.Client.Models.Proveedor;

namespace LIBRERIA_M.Client.Services
{
    public class CompraService
    {
        private readonly HttpClient _http;

        public CompraService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<CompraListadoDto>> ListarCompras(string? busqueda = null, int? idProveedor = null, DateTime? fechaDesde = null, DateTime? fechaHasta = null, string? estado = null)
        {
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(busqueda))
                queryParams.Add($"busqueda={Uri.EscapeDataString(busqueda)}");

            if (idProveedor.HasValue)
                queryParams.Add($"idProveedor={idProveedor.Value}");

            if (fechaDesde.HasValue)
                queryParams.Add($"fechaDesde={fechaDesde.Value:yyyy-MM-dd}");

            if (fechaHasta.HasValue)
                queryParams.Add($"fechaHasta={fechaHasta.Value:yyyy-MM-dd}");

            if (!string.IsNullOrWhiteSpace(estado))
                queryParams.Add($"estado={Uri.EscapeDataString(estado)}");

            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : string.Empty;

            var resultado = await _http.GetFromJsonAsync<List<CompraListadoDto>>($"api/compras{queryString}");
            return resultado ?? new List<CompraListadoDto>();
        }

        public async Task<CompraDetalleCompletoDto?> ObtenerCompraPorId(int id)
        {
            return await _http.GetFromJsonAsync<CompraDetalleCompletoDto>($"api/compras/{id}");
        }

        // Devuelve la compra creada (con su número COMP-XXXXXX). Si falla, lanza una Exception con el mensaje real.
        public async Task<CompraResultadoDto> CrearCompra(CrearCompraDto compraDto)
        {
            var respuesta = await _http.PostAsJsonAsync("api/compras", compraDto);
            await LanzarSiHayError(respuesta);

            return await respuesta.Content.ReadFromJsonAsync<CompraResultadoDto>() ?? new CompraResultadoDto();
        }

        // Si falla, lanza una Exception con el mensaje real; si sale bien devuelve true.
        public async Task<bool> RegistrarPago(RegistrarPagoProveedorDto pagoDto)
        {
            var respuesta = await _http.PostAsJsonAsync("api/compras/pagos", pagoDto);
            await LanzarSiHayError(respuesta);
            return true;
        }

        public async Task<List<ProveedorSelectorDto>> ObtenerProveedoresSelector()
        {
            var resultado = await _http.GetFromJsonAsync<List<ProveedorSelectorDto>>("api/compras/proveedores");
            return resultado ?? new List<ProveedorSelectorDto>();
        }

        // Lee el campo "mensaje" que manda la API (THROW de los procedimientos)
        private static async Task LanzarSiHayError(HttpResponseMessage respuesta)
        {
            if (respuesta.IsSuccessStatusCode)
                return;

            var contenido = await respuesta.Content.ReadAsStringAsync();

            try
            {
                using var doc = JsonDocument.Parse(contenido);

                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("mensaje", out var mensaje)
                    && mensaje.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(mensaje.GetString()))
                {
                    throw new Exception(mensaje.GetString());
                }
            }
            catch (JsonException)
            {
                // No era un JSON
            }

            if (respuesta.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new Exception("No tiene permiso para realizar esta acción.");

            throw new Exception("No se pudo completar la operación. Intentá nuevamente.");
        }
    }
}
