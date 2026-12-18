using System.Security.Claims;

namespace LIBRERIA_M.Seguridad
{
 
    public static class UsuarioActualExtensions
    {
        public static int ObtenerIdUsuario(this ClaimsPrincipal usuario)
        {
            var texto = usuario.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(texto, out var id) ? id : 0;
        }
    }
}
