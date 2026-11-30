using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LIBRERIA_M.Client.Models.Auth;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace LIBRERIA_M.Client.Services
{
    /// Maneja la sesión de la persona que usa el sistema:
    ///  - Guarda el JWT y los datos del usuario SOLO en memoria (se pierde al recargar la página).
    ///  - Al recargar, recupera la sesión pidiendo un JWT nuevo con la cookie del refresh token.
    ///  - Hace login, registro, renovación, cambio de contraseña y cierre de sesión contra api/auth.
    public class AuthService
    {
        private readonly HttpClient _http;
        private readonly SemaphoreSlim _bloqueoRenovacion = new SemaphoreSlim(1, 1);
        private Task? _restauracion;

        public AuthService(NavigationManager navigation)
        {
            // Este cliente HTTP es PROPIO y no usa el manejador de tokens:
            // si lo usara, al renovar la sesión se llamaría a sí mismo en un ciclo infinito.
            _http = new HttpClient { BaseAddress = new Uri(navigation.BaseUri) };
        }

        /// JWT actual (null si no hay sesión).
        public string? AccessToken { get; private set; }

        /// Fecha y hora (UTC) en que vence el JWT actual.
        public DateTime ExpiraEnUtc { get; private set; }

        public UsuarioSesionDto? UsuarioActual { get; private set; }

        public bool EstaAutenticado => UsuarioActual != null && !string.IsNullOrEmpty(AccessToken);

        /// Se dispara cada vez que la sesión se inicia o se cierra.
        public event Action? SesionCambiada;

        // ==========================================
        // 1. LOGIN Y REGISTRO
        // ==========================================

        public async Task<(bool Exito, string Mensaje)> LoginAsync(LoginDto datos)
        {
            try
            {
                using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/login", datos);
                using var respuesta = await _http.SendAsync(peticion);

                if (!respuesta.IsSuccessStatusCode)
                {
                    return (false, await LeerMensajeAsync(respuesta, "No se pudo iniciar sesión."));
                }

                var auth = await respuesta.Content.ReadFromJsonAsync<AuthResponseDto>();

                if (auth == null || string.IsNullOrEmpty(auth.AccessToken))
                {
                    return (false, "La respuesta del servidor no es válida.");
                }

                GuardarSesion(auth);
                return (true, string.Empty);
            }
            catch (HttpRequestException)
            {
                return (false, "No se pudo conectar con el servidor. Intentá nuevamente.");
            }
            catch (Exception)
            {
                return (false, "Ocurrió un error inesperado al iniciar sesión. Intentá nuevamente.");
            }
        }

        public async Task<(bool Exito, string Mensaje)> RegistrarAsync(RegistroDto datos)
        {
            try
            {
                using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/registro", datos);
                using var respuesta = await _http.SendAsync(peticion);

                if (!respuesta.IsSuccessStatusCode)
                {
                    return (false, await LeerMensajeAsync(respuesta, "No se pudo completar el registro."));
                }

                return (true, await LeerMensajeAsync(respuesta, "Cuenta creada correctamente."));
            }
            catch (HttpRequestException)
            {
                return (false, "No se pudo conectar con el servidor. Intentá nuevamente.");
            }
            catch (Exception)
            {
                return (false, "Ocurrió un error inesperado al registrarte. Intentá nuevamente.");
            }
        }

        // ==========================================
        // 2. RESTAURAR Y RENOVAR LA SESIÓN
        // ==========================================

        /// Al abrir o recargar la página intenta recuperar la sesión con la cookie del refresh token.
        /// Todos los que la llamen esperan al mismo intento (se hace una sola vez).
        public Task RestaurarSesionAsync()
        {
            _restauracion ??= RenovarSesionAsync();
            return _restauracion;
        }

        /// Pide un JWT nuevo usando la cookie del refresh token (que viaja sola).
        /// Si varias partes de la aplicación lo piden a la vez, se renueva una sola vez:
        /// el refresh token es de un solo uso y renovarlo dos veces cerraría la sesión.
        public async Task<bool> RenovarSesionAsync()
        {
            var tokenAnterior = AccessToken;

            await _bloqueoRenovacion.WaitAsync();
            try
            {
                // Mientras esperaba, otra tarea ya pudo haber renovado el token.
                if (!string.IsNullOrEmpty(AccessToken) && AccessToken != tokenAnterior)
                {
                    return true;
                }

                try
                {
                    using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/refresh");
                    using var respuesta = await _http.SendAsync(peticion);

                    // 204 = no hay cookie de sesión (la persona todavía no inició sesión).
                    // No es un error: simplemente no hay sesión que restaurar.
                    if (respuesta.StatusCode == HttpStatusCode.NoContent)
                    {
                        LimpiarSesion();
                        return false;
                    }

                    if (!respuesta.IsSuccessStatusCode)
                    {
                        LimpiarSesion();
                        return false;
                    }

                    var auth = await respuesta.Content.ReadFromJsonAsync<AuthResponseDto>();

                    if (auth == null || string.IsNullOrEmpty(auth.AccessToken))
                    {
                        LimpiarSesion();
                        return false;
                    }

                    GuardarSesion(auth);
                    return true;
                }
                catch (HttpRequestException)
                {
                    // Sin conexión: no se cierra la sesión, puede ser algo momentáneo.
                    return false;
                }
                catch (Exception)
                {
                    // Respuesta inesperada del servidor: se considera que no hay sesión válida.
                    LimpiarSesion();
                    return false;
                }
            }
            finally
            {
                _bloqueoRenovacion.Release();
            }
        }

        /// Devuelve un JWT vigente (lo renueva si le quedan menos de 30 segundos) o null si no hay sesión.
        public async Task<string?> ObtenerTokenValidoAsync()
        {
            await RestaurarSesionAsync();

            if (string.IsNullOrEmpty(AccessToken))
            {
                return null;
            }

            if (ExpiraEnUtc <= DateTime.UtcNow.AddSeconds(30))
            {
                if (!await RenovarSesionAsync())
                {
                    return null;
                }
            }

            return AccessToken;
        }

        // ==========================================
        // 3. CAMBIAR LA PROPIA CONTRASEÑA
        // ==========================================

        /// Cambia la contraseña de la persona con la sesión iniciada (Dueña o Empleada).
        /// El servidor cierra todas sus sesiones y devuelve una sesión nueva para este navegador,
        /// que se guarda acá para que no tenga que volver a ingresar.
        /// Este método usa el cliente propio, por eso agrega el token a mano.
        public async Task<(bool Exito, string Mensaje)> CambiarPasswordAsync(CambiarPasswordDto datos)
        {
            try
            {
                var token = await ObtenerTokenValidoAsync();

                if (string.IsNullOrEmpty(token))
                {
                    return (false, "Tu sesión venció. Iniciá sesión nuevamente.");
                }

                using var peticion = CrearPeticion(HttpMethod.Put, "api/auth/password", datos);
                peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                using var respuesta = await _http.SendAsync(peticion);

                if (!respuesta.IsSuccessStatusCode)
                {
                    return (false, await LeerMensajeAsync(respuesta, "No se pudo cambiar la contraseña."));
                }

                var auth = await respuesta.Content.ReadFromJsonAsync<AuthResponseDto>();

                if (auth == null || string.IsNullOrEmpty(auth.AccessToken))
                {
                    return (false, "La contraseña se cambió, pero la respuesta del servidor no es válida. Cerrá sesión y volvé a ingresar.");
                }

                GuardarSesion(auth);
                return (true, "La contraseña se cambió correctamente.");
            }
            catch (HttpRequestException)
            {
                return (false, "No se pudo conectar con el servidor. Intentá nuevamente.");
            }
            catch (Exception)
            {
                return (false, "Ocurrió un error inesperado al cambiar la contraseña. Intentá nuevamente.");
            }
        }

        // ==========================================
        // 4. CERRAR SESIÓN
        // ==========================================

        /// Revoca el refresh token en el servidor y borra la sesión de la memoria.
        public async Task CerrarSesionAsync()
        {
            try
            {
                using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/logout");
                using var respuesta = await _http.SendAsync(peticion);
            }
            catch (HttpRequestException)
            {
                // Aunque falle el aviso al servidor, la sesión se cierra igual en este navegador.
            }

            LimpiarSesion();
        }

        /// Borra la sesión solo en este navegador (se usa cuando el servidor ya no la acepta).
        public void CerrarSesionLocal()
        {
            LimpiarSesion();
        }

        // ==========================================
        // MÉTODOS AUXILIARES
        // ==========================================

        private void GuardarSesion(AuthResponseDto auth)
        {
            AccessToken = auth.AccessToken;
            ExpiraEnUtc = DateTime.SpecifyKind(auth.ExpiraEnUtc, DateTimeKind.Utc);
            UsuarioActual = auth.Usuario;
            SesionCambiada?.Invoke();
        }

        private void LimpiarSesion()
        {
            var habiaSesion = UsuarioActual != null || !string.IsNullOrEmpty(AccessToken);

            AccessToken = null;
            ExpiraEnUtc = default;
            UsuarioActual = null;

            if (habiaSesion)
            {
                SesionCambiada?.Invoke();
            }
        }

        /// Arma el pedido. Se indica que incluya cookies para que viaje la del refresh token.
        private static HttpRequestMessage CrearPeticion(HttpMethod metodo, string url, object? cuerpo = null)
        {
            var peticion = new HttpRequestMessage(metodo, url);

            if (cuerpo != null)
            {
                peticion.Content = JsonContent.Create(cuerpo);
            }

            peticion.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
            return peticion;
        }

        /// Lee el campo "mensaje" que devuelve la API (por ejemplo: { "mensaje": "..." }).
        private static async Task<string> LeerMensajeAsync(HttpResponseMessage respuesta, string mensajePorDefecto)
        {
            try
            {
                var cuerpo = await respuesta.Content.ReadFromJsonAsync<RespuestaMensaje>();

                if (!string.IsNullOrWhiteSpace(cuerpo?.Mensaje))
                {
                    return cuerpo.Mensaje;
                }
            }
            catch (Exception)
            {
                // El cuerpo no era JSON: se usa el mensaje por defecto.
            }

            return mensajePorDefecto;
        }

        private class RespuestaMensaje
        {
            public string? Mensaje { get; set; }
        }
    }
}
