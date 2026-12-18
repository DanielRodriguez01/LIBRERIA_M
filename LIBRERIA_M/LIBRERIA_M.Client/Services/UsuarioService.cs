using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LIBRERIA_M.Client.Models.Auth;

namespace LIBRERIA_M.Client.Services
{
    
    public class UsuarioService
    {
        private readonly HttpClient _http;

        public UsuarioService(HttpClient http)
        {
            _http = http;
        }


        public async Task<List<UsuarioAdminDto>> ObtenerUsuarios()
        {
            var response = await _http.GetAsync("api/usuarios");
            await ProcesarRespuestaError(response);

            var usuarios = await response.Content.ReadFromJsonAsync<List<UsuarioAdminDto>>();
            return usuarios ?? new List<UsuarioAdminDto>();
        }

        public async Task<UsuarioAdminDto?> ObtenerPorId(int idUsuario)
        {
            var response = await _http.GetAsync($"api/usuarios/{idUsuario}");
            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<UsuarioAdminDto>();
        }


        public async Task<UsuarioAdminDto?> ActualizarUsuario(int idUsuario, ActualizarUsuarioDto datos)
        {
            var response = await _http.PutAsJsonAsync($"api/usuarios/{idUsuario}", datos);
            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<UsuarioAdminDto>();
        }

        public async Task RestablecerPassword(int idUsuario, RestablecerPasswordDto datos)
        {
            var response = await _http.PutAsJsonAsync($"api/usuarios/{idUsuario}/password", datos);
            await ProcesarRespuestaError(response);
        }

        public async Task DesactivarUsuario(int idUsuario)
        {
            var response = await _http.PatchAsync($"api/usuarios/{idUsuario}/desactivar", null);
            await ProcesarRespuestaError(response);
        }

        public async Task ReactivarUsuario(int idUsuario)
        {
            var response = await _http.PatchAsync($"api/usuarios/{idUsuario}/reactivar", null);
            await ProcesarRespuestaError(response);
        }

        private static async Task ProcesarRespuestaError(HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new Exception("No tenés permiso para realizar esta acción.");
            }

            var content = await response.Content.ReadAsStringAsync();

            try
            {
                using var doc = JsonDocument.Parse(content);

                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("mensaje", out var mensajeProp))
                {
                    var texto = mensajeProp.GetString();

                    if (!string.IsNullOrWhiteSpace(texto))
                    {
                        throw new Exception(texto);
                    }
                }
            }
            catch (JsonException)
            {
            }

            throw new Exception(!string.IsNullOrWhiteSpace(content)
                ? content
                : "Ocurrió un error inesperado al procesar la solicitud.");
        }
    }
}
