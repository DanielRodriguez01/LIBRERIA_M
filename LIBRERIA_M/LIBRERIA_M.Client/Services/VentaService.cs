using LIBRERIA_M.Client.Models.Ventas;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;

namespace LIBRERIA_M.Client.Services
{
    public class VentaService
    {
        private readonly HttpClient _http;

        public VentaService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<VentaListadoDto>> ListarVentas(string? buscar = null, DateTime? fechaInicio = null, DateTime? fechaFin = null, string? estado = null)
        {
            var query = HttpUtility.ParseQueryString(string.Empty);

            if (!string.IsNullOrWhiteSpace(buscar))
                query["buscar"] = buscar;

            if (fechaInicio.HasValue)
                query["fechaInicio"] = fechaInicio.Value.ToString("yyyy-MM-dd");

            if (fechaFin.HasValue)
                query["fechaFin"] = fechaFin.Value.ToString("yyyy-MM-dd");

            if (!string.IsNullOrWhiteSpace(estado))
                query["estado"] = estado;

            string url = "api/Ventas";
            if (query.Count > 0)
                url += "?" + query.ToString();

            return await _http.GetFromJsonAsync<List<VentaListadoDto>>(url) ?? new List<VentaListadoDto>();
        }

        public async Task<VentaDetalleCompletoDto?> ObtenerVentaPorId(int idVenta)
        {
            return await _http.GetFromJsonAsync<VentaDetalleCompletoDto>($"api/Ventas/{idVenta}");
        }

        public async Task<List<PagoVentaListadoDto>> ObtenerPagosVenta(int idVenta)
        {
            return await _http.GetFromJsonAsync<List<PagoVentaListadoDto>>($"api/Ventas/{idVenta}/pagos") ?? new List<PagoVentaListadoDto>();
        }

        public async Task<NumeroFacturaDto?> GenerarNumeroFactura()
        {
            return await _http.GetFromJsonAsync<NumeroFacturaDto>("api/Ventas/siguiente-numero");
        }

        public async Task<VentaDetalleCompletoDto?> CrearVenta(VentaCreacionDto ventaDto)
        {
            var response = await _http.PostAsJsonAsync("api/Ventas", ventaDto);

            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<VentaDetalleCompletoDto>();
        }

        public async Task<RespuestaPagoVentaDto?> RegistrarPago(PagoVentaCreacionDto pagoDto)
        {
            var response = await _http.PostAsJsonAsync("api/Ventas/pago", pagoDto);

            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<RespuestaPagoVentaDto>();
        }

        private static async Task ProcesarRespuestaError(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            var content = await response.Content.ReadAsStringAsync();

            try
            {
                using var doc = JsonDocument.Parse(content);

                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("mensaje", out var mensajeProp)
                        && mensajeProp.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(mensajeProp.GetString()))
                    {
                        throw new Exception(mensajeProp.GetString());
                    }

                    if (doc.RootElement.TryGetProperty("errors", out var erroresProp)
                        && erroresProp.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var campo in erroresProp.EnumerateObject())
                        {
                            if (campo.Value.ValueKind != JsonValueKind.Array)
                                continue;

                            foreach (var error in campo.Value.EnumerateArray())
                            {
                                var texto = error.GetString();

                                if (!string.IsNullOrWhiteSpace(texto))
                                    throw new Exception(texto);
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new Exception("No tiene permiso para realizar esta acción.");

            throw new Exception(!string.IsNullOrWhiteSpace(content)
                ? content
                : "Ocurrió un error inesperado al procesar la solicitud.");
        }
    }
}
