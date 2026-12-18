using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LIBRERIA_M.Client.Models.Auth;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace LIBRERIA_M.Client.Services
{
    public class AuthService
    {
        private readonly HttpClient _http;
        private readonly SemaphoreSlim _bloqueoRenovacion = new SemaphoreSlim(1, 1);
        private Task? _restauracion;

        public AuthService(NavigationManager navigation)
        {
            
            _http = new HttpClient { BaseAddress = new Uri(navigation.BaseUri) };
        }

        public string? AccessToken { get; private set; }

        public DateTime ExpiraEnUtc { get; private set; }

        public UsuarioSesionDto? UsuarioActual { get; private set; }

        public bool EstaAutenticado => UsuarioActual != null && !string.IsNullOrEmpty(AccessToken);

        public event Action? SesionCambiada;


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

        
        public Task RestaurarSesionAsync()
        {
            _restauracion ??= RenovarSesionAsync();
            return _restauracion;
        }

      
        public async Task<bool> RenovarSesionAsync()
        {
            var tokenAnterior = AccessToken;

            await _bloqueoRenovacion.WaitAsync();
            try
            {
                if (!string.IsNullOrEmpty(AccessToken) && AccessToken != tokenAnterior)
                {
                    return true;
                }

                try
                {
                    using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/refresh");
                    using var respuesta = await _http.SendAsync(peticion);

                    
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
                    return false;
                }
                catch (Exception)
                {
                    LimpiarSesion();
                    return false;
                }
            }
            finally
            {
                _bloqueoRenovacion.Release();
            }
        }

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

        
        public async Task CerrarSesionAsync()
        {
            try
            {
                using var peticion = CrearPeticion(HttpMethod.Post, "api/auth/logout");
                using var respuesta = await _http.SendAsync(peticion);
            }
            catch (HttpRequestException)
            {
            }

            LimpiarSesion();
        }

        public void CerrarSesionLocal()
        {
            LimpiarSesion();
        }

        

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
                
            }

            return mensajePorDefecto;
        }

        private class RespuestaMensaje
        {
            public string? Mensaje { get; set; }
        }
    }
}
