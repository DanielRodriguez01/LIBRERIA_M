using LIBRERIA_M.Client.Models.Proveedor;
using System.Net.Http.Json;
using System.Text.Json;

namespace LIBRERIA_M.Client.Services
{
    public class ProveedorService
    {
        private readonly HttpClient _http;

        public ProveedorService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<ProveedorDto>> ListarProveedores(bool soloActivos = true)
        {
            var proveedores = await _http.GetFromJsonAsync<List<ProveedorDto>>($"api/proveedores?soloActivos={soloActivos}");
            return proveedores ?? new List<ProveedorDto>();
        }

        public async Task<List<ProveedorDto>> BuscarProveedores(string? termino, bool soloActivos = true)
        {
            var proveedores = await _http.GetFromJsonAsync<List<ProveedorDto>>($"api/proveedores/buscar?termino={Uri.EscapeDataString(termino ?? "")}&soloActivos={soloActivos}");
            return proveedores ?? new List<ProveedorDto>();
        }

        public async Task<ProveedorDto?> ObtenerProveedorPorId(int id)
        {
            return await _http.GetFromJsonAsync<ProveedorDto>($"api/proveedores/{id}");
        }

        // CAMBIO: ahora lee el mensaje real de la API (por ejemplo "CUIT duplicado")
        // en lugar del texto genérico del código de estado.
        public async Task<int> CrearProveedor(CrearProveedorDto proveedor)
        {
            var response = await _http.PostAsJsonAsync("api/proveedores", proveedor);
            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<int>();
        }

        public async Task ActualizarProveedor(ActualizarProveedorDto proveedor)
        {
            var response = await _http.PutAsJsonAsync($"api/proveedores/{proveedor.IdProveedor}", proveedor);
            response.EnsureSuccessStatusCode();
        }

        public async Task DesactivarProveedor(int idProveedor)
        {
            var response = await _http.PatchAsync($"api/proveedores/{idProveedor}/desactivar", null);
            response.EnsureSuccessStatusCode();
        }

        public async Task ActivarProveedor(int idProveedor)
        {
            var response = await _http.PatchAsync($"api/proveedores/{idProveedor}/activar", null);
            response.EnsureSuccessStatusCode();
        }

        public async Task<ProveedorResumenDto?> ObtenerResumenProveedor(int idProveedor)
        {
            return await _http.GetFromJsonAsync<ProveedorResumenDto>($"api/proveedores/{idProveedor}/resumen");
        }

        public async Task<List<ProveedorHistorialCompraDto>> ObtenerHistorialComprasProveedor(int idProveedor)
        {
            var compras = await _http.GetFromJsonAsync<List<ProveedorHistorialCompraDto>>($"api/proveedores/{idProveedor}/compras");
            return compras ?? new List<ProveedorHistorialCompraDto>();
        }

        public async Task<List<ProveedorHistorialPagoDto>> ObtenerHistorialPagosProveedor(int idProveedor)
        {
            var pagos = await _http.GetFromJsonAsync<List<ProveedorHistorialPagoDto>>($"api/proveedores/{idProveedor}/pagos");
            return pagos ?? new List<ProveedorHistorialPagoDto>();
        }

        public async Task<bool> RegistrarPagoProveedor(RegistrarPagoProveedorDto dto)
        {
            var response = await _http.PostAsJsonAsync("api/proveedores/pagos", dto);
            return response.IsSuccessStatusCode;
        }

        // ==========================================
        // MANEJO DE ERRORES DE LA API (campo "mensaje")
        // ==========================================
        private static async Task ProcesarRespuestaError(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
                return;

            var content = await response.Content.ReadAsStringAsync();

            try
            {
                using var doc = JsonDocument.Parse(content);

                if (doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("mensaje", out var mensajeProp)
                    && mensajeProp.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(mensajeProp.GetString()))
                {
                    throw new Exception(mensajeProp.GetString());
                }
            }
            catch (JsonException)
            {
                // Si no es un JSON, se usa el texto tal cual
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new Exception("No tiene permiso para realizar esta acción.");

            throw new Exception(!string.IsNullOrWhiteSpace(content)
                ? LimpiarMensajeTecnico(content)
                : "Ocurrió un error inesperado al procesar la solicitud.");
        }

        // Si el servidor mandó una traza técnica completa, por ejemplo:
        //   "Microsoft.Data.SqlClient.SqlException (0x80131904): Ya existe un proveedor ... CUIT.
        //      at Microsoft.Data.SqlClient..."
        // se deja solo el mensaje para la persona: "Ya existe un proveedor ... CUIT."
        private static string LimpiarMensajeTecnico(string contenido)
        {
            var texto = contenido.Trim();
            var primeraLinea = texto.Split('\n')[0].Trim();

            var indiceException = primeraLinea.IndexOf("Exception", StringComparison.Ordinal);

            if (indiceException >= 0)
            {
                var indiceMensaje = primeraLinea.IndexOf(": ", indiceException, StringComparison.Ordinal);

                if (indiceMensaje >= 0)
                {
                    var mensaje = primeraLinea.Substring(indiceMensaje + 2).Trim();

                    if (!string.IsNullOrWhiteSpace(mensaje))
                        return mensaje;
                }
            }

            // Si trae líneas de traza ("   at ..."), solo se usa la primera
            return texto.Contains("\n   at ", StringComparison.Ordinal) ? primeraLinea : texto;
        }
    }
}
