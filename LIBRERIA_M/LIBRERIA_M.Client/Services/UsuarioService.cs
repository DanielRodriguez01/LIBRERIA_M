using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LIBRERIA_M.Client.Models.Auth;

namespace LIBRERIA_M.Client.Services
{
    /// Administración de usuarios (solo Dueña). Usa el HttpClient por defecto,
    /// que agrega solo el token de la sesión a cada pedido.
    public class UsuarioService
    {
        private readonly HttpClient _http;

        public UsuarioService(HttpClient http)
        {
            _http = http;
        }

        // ==========================================
        // 1. CONSULTAS
        // ==========================================

        public async Task<List<UsuarioAdminDto>> ObtenerUsuariosAsync()
        {
            var response = await _http.GetAsync("api/usuarios");
            await ProcesarRespuestaError(response);

            var usuarios = await response.Content.ReadFromJsonAsync<List<UsuarioAdminDto>>();
            return usuarios ?? new List<UsuarioAdminDto>();
        }

        public async Task<UsuarioAdminDto?> ObtenerPorIdAsync(int idUsuario)
        {
            var response = await _http.GetAsync($"api/usuarios/{idUsuario}");
            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<UsuarioAdminDto>();
        }

        // ==========================================
        // 2. MODIFICAR Y RESTABLECER CONTRASEÑA
        // ==========================================

        public async Task<UsuarioAdminDto?> ActualizarUsuarioAsync(int idUsuario, ActualizarUsuarioDto datos)
        {
            var response = await _http.PutAsJsonAsync($"api/usuarios/{idUsuario}", datos);
            await ProcesarRespuestaError(response);

            return await response.Content.ReadFromJsonAsync<UsuarioAdminDto>();
        }

        public async Task RestablecerPasswordAsync(int idUsuario, RestablecerPasswordDto datos)
        {
            var response = await _http.PutAsJsonAsync($"api/usuarios/{idUsuario}/password", datos);
            await ProcesarRespuestaError(response);
        }

        // ==========================================
        // 3. DESACTIVAR Y REACTIVAR
        // ==========================================

        public async Task DesactivarUsuarioAsync(int idUsuario)
        {
            var response = await _http.PatchAsync($"api/usuarios/{idUsuario}/desactivar", null);
            await ProcesarRespuestaError(response);
        }

        public async Task ReactivarUsuarioAsync(int idUsuario)
        {
            var response = await _http.PatchAsync($"api/usuarios/{idUsuario}/reactivar", null);
            await ProcesarRespuestaError(response);
        }

        // ==========================================
        // MANEJO DE ERRORES DE LA API
        // ==========================================

        /// Si la respuesta no fue correcta, lanza una Exception con el campo "mensaje" que devuelve la API.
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
                // Si no es un JSON formateado, continuamos
            }

            throw new Exception(!string.IsNullOrWhiteSpace(content)
                ? content
                : "Ocurrió un error inesperado al procesar la solicitud.");
        }
    }
}
