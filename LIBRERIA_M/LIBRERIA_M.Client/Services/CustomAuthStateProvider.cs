using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace LIBRERIA_M.Client.Services
{
    public class CustomAuthStateProvider : AuthenticationStateProvider, IDisposable
    {
        private readonly AuthService _auth;

        public CustomAuthStateProvider(AuthService auth)
        {
            _auth = auth;
            _auth.SesionCambiada += AlCambiarSesion;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            await _auth.RestaurarSesionAsync();
            return ConstruirEstado();
        }

        private void AlCambiarSesion()
        {
            NotifyAuthenticationStateChanged(Task.FromResult(ConstruirEstado()));
        }

        private AuthenticationState ConstruirEstado()
        {
            var usuario = _auth.UsuarioActual;

            if (usuario == null || !_auth.EstaAutenticado)
            {
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, $"{usuario.Nombre} {usuario.Apellido}".Trim()),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, usuario.Rol)
            };

            var identidad = new ClaimsIdentity(claims, authenticationType: "jwt");
            return new AuthenticationState(new ClaimsPrincipal(identidad));
        }

        public void Dispose()
        {
            _auth.SesionCambiada -= AlCambiarSesion;
        }
    }
}
