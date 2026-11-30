using System.Security.Claims;

namespace LIBRERIA_M.Seguridad
{
    /// Permite que cualquier controlador sepa QUIÉN está haciendo la operación,
    /// leyendo el IdUsuario que viaja dentro del JWT (nunca de lo que mande la pantalla).
    public static class UsuarioActualExtensions
    {
        /// Devuelve el IdUsuario de la sesión, o 0 si el token no lo trae o no es válido.
        public static int ObtenerIdUsuario(this ClaimsPrincipal usuario)
        {
            var texto = usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(texto, out var id) ? id : 0;
        }
    }
}
