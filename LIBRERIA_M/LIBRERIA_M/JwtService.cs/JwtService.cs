using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LIBRERIA_M.Models.Auth;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LIBRERIA_M.Seguridad
{
    /// Crea los tokens del login:
    ///  - JWT (access token): vida corta, lleva id, nombre, correo y rol. Va firmado con Jwt:Key.
    ///  - Refresh token: cadena aleatoria larga. En la base solo se guarda su hash SHA-256.
    public class JwtService
    {
        private readonly string _key;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly int _minutosAccessToken;
        private readonly int _diasRefreshToken;

        public JwtService(IConfiguration configuration)
        {
            _key = configuration["Jwt:Key"]
                   ?? throw new InvalidOperationException("Falta configurar Jwt:Key en appsettings.");
            _issuer = configuration["Jwt:Issuer"]
                      ?? throw new InvalidOperationException("Falta configurar Jwt:Issuer en appsettings.");
            _audience = configuration["Jwt:Audience"]
                        ?? throw new InvalidOperationException("Falta configurar Jwt:Audience en appsettings.");

            // Si no están configurados, se usan los valores acordados: 15 minutos y 7 días.
            _minutosAccessToken = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var minutos) && minutos > 0
                ? minutos
                : 15;
            _diasRefreshToken = int.TryParse(configuration["Jwt:RefreshTokenDays"], out var dias) && dias > 0
                ? dias
                : 7;
        }

        /// Cuántos días dura un refresh token.
        public int DiasRefreshToken => _diasRefreshToken;

        /// Crea el JWT firmado. Devuelve el token y su fecha de vencimiento (UTC).
        public (string Token, DateTime ExpiraUtc) CrearAccessToken(Usuario usuario)
        {
            var expiraUtc = DateTime.UtcNow.AddMinutes(_minutosAccessToken);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
                new Claim(ClaimTypes.Name, $"{usuario.Nombre} {usuario.Apellido}".Trim()),
                new Claim(ClaimTypes.Email, usuario.Email),
                new Claim(ClaimTypes.Role, RolesUsuario.DesdeBase(usuario.Rol))
            };

            var credenciales = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_key)),
                SecurityAlgorithms.HmacSha256);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = expiraUtc,
                Issuer = _issuer,
                Audience = _audience,
                SigningCredentials = credenciales
            };

            var token = new JsonWebTokenHandler().CreateToken(descriptor);

            return (token, expiraUtc);
        }

        /// Genera un refresh token aleatorio (64 bytes) en formato Base64 seguro para URL y cookies.
        public string GenerarRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);

            return Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        /// Calcula el hash SHA-256 (en Base64, 44 caracteres) del refresh token.
        /// Es lo único que se guarda en la base de datos.
        public string CalcularHash(string refreshToken)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
            return Convert.ToBase64String(hash);
        }
    }
}
