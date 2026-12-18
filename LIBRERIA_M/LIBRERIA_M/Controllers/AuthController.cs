using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Repositories.Usuarios;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private const string NombreCookieRefresh = "refreshToken";
        private const string RutaCookieRefresh = "/api/auth";
        private const string MensajeCredencialesInvalidas = "Correo o contraseña incorrectos.";

       
        private static readonly string HashFicticio =
            new PasswordHasher<Usuario>().HashPassword(new Usuario(), "ContraseñaFicticia123");

        private readonly IUsuarioRepository _usuarios;
        private readonly JwtService _jwt;
        private readonly IPasswordHasher<Usuario> _passwordHasher;
        private readonly IConfiguration _configuration;

        public AuthController(
            IUsuarioRepository usuarios,
            JwtService jwt,
            IPasswordHasher<Usuario> passwordHasher,
            IConfiguration configuration)
        {
            _usuarios = usuarios;
            _jwt = jwt;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
        }

       
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new { mensaje = "Ingresá tu correo y tu contraseña." });
            }

            var email = dto.Email.Trim().ToLowerInvariant();

            try
            {
                var usuario = await _usuarios.ObtenerPorEmail(email);

                if (usuario == null)
                {
                    _passwordHasher.VerifyHashedPassword(new Usuario(), HashFicticio, dto.Password);
                    return Unauthorized(new { mensaje = MensajeCredencialesInvalidas });
                }

                
                if (!usuario.Estado || !PasswordCorrecta(usuario, dto.Password))
                {
                    return Unauthorized(new { mensaje = MensajeCredencialesInvalidas });
                }

                var sesion = await EmitirSesionAsync(usuario);
                return Ok(sesion);
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo iniciar sesión por un problema con la base de datos. Intentá nuevamente." });
            }
        }

        
        [AllowAnonymous]
        [HttpPost("registro")]
        public async Task<IActionResult> Registrar([FromBody] RegistroDto dto)
        {
            var nombre = (dto.Nombre ?? string.Empty).Trim();
            var apellido = (dto.Apellido ?? string.Empty).Trim();
            var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();
            var tipoCuenta = (dto.TipoCuenta ?? string.Empty).Trim().ToUpperInvariant();
            var password = dto.Password ?? string.Empty;
            var repetirPassword = dto.RepetirPassword ?? string.Empty;
            var codigo = (dto.CodigoAutorizacion ?? string.Empty).Trim();

            if (nombre.Length == 0 || apellido.Length == 0 || email.Length == 0 ||
                password.Length == 0 || repetirPassword.Length == 0 || codigo.Length == 0)
            {
                return BadRequest(new { mensaje = "Completá todos los datos obligatorios." });
            }

            if (!EmailValido(email))
            {
                return BadRequest(new { mensaje = "El correo electrónico no es válido." });
            }

            if (tipoCuenta != "DUENA" && tipoCuenta != "EMPLEADA")
            {
                return BadRequest(new { mensaje = "Elegí un tipo de cuenta válido." });
            }

            if (password != repetirPassword)
            {
                return BadRequest(new { mensaje = "Las contraseñas no coinciden." });
            }

            var errorPassword = PoliticaPassword.Validar(password);
            if (errorPassword != null)
            {
                return BadRequest(new { mensaje = errorPassword });
            }

            var claveConfiguracion = tipoCuenta == "DUENA" ? "Registro:CodigoDuena" : "Registro:CodigoEmpleada";
            var codigoEsperado = _configuration[claveConfiguracion];

            if (string.IsNullOrWhiteSpace(codigoEsperado) || codigoEsperado.StartsWith("REEMPLAZAR"))
            {
                return StatusCode(500, new { mensaje = "El registro no está disponible: falta configurar el código de autorización en el servidor." });
            }

            if (!CodigosIguales(codigo, codigoEsperado))
            {
                return BadRequest(new { mensaje = "El código de autorización no es válido." });
            }

            var hash = _passwordHasher.HashPassword(new Usuario { Email = email }, password);

            var (usuario, error) = await _usuarios.Registrar(nombre, apellido, email, hash, tipoCuenta);

            if (usuario == null)
            {
                return BadRequest(new { mensaje = error ?? "No se pudo completar el registro." });
            }

            return Ok(new { mensaje = "Cuenta creada correctamente. Ya podés iniciar sesión." });
        }

       
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies[NombreCookieRefresh];

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return NoContent();
            }

            try
            {
                var hash = _jwt.CalcularHash(refreshToken);
                var registro = await _usuarios.ObtenerRefreshToken(hash);

                if (registro == null)
                {
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });
                }

                if (registro.Revocado)
                {
                    await _usuarios.RevocarTodosDelUsuario(registro.IdUsuario);
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión ya no es válida. Iniciá sesión nuevamente." });
                }

                var venceUtc = DateTime.SpecifyKind(registro.FechaExpiracion, DateTimeKind.Utc);
                if (venceUtc <= DateTime.UtcNow)
                {
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión venció. Iniciá sesión nuevamente." });
                }

                var usuario = await _usuarios.ObtenerPorId(registro.IdUsuario);
                if (usuario == null || !usuario.Estado)
                {
                    await _usuarios.RevocarRefreshToken(hash);
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La cuenta no está disponible." });
                }

                await _usuarios.RevocarRefreshToken(hash);
                var sesion = await EmitirSesionAsync(usuario);
                return Ok(sesion);
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo renovar la sesión por un problema con la base de datos." });
            }
        }

       
        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies[NombreCookieRefresh];

            try
            {
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    await _usuarios.RevocarRefreshToken(_jwt.CalcularHash(refreshToken));
                }

                BorrarCookieRefresh();
                return Ok(new { mensaje = "Sesión cerrada correctamente." });
            }
            catch (SqlException)
            {
                BorrarCookieRefresh();
                return StatusCode(500, new { mensaje = "No se pudo cerrar la sesión en el servidor." });
            }
        }

        

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var idTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idTexto, out var idUsuario))
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            var usuario = await _usuarios.ObtenerPorId(idUsuario);

            if (usuario == null || !usuario.Estado)
            {
                return Unauthorized(new { mensaje = "La cuenta no está disponible." });
            }

            return Ok(ConstruirUsuarioSesion(usuario));
        }

       
        [Authorize]
        [HttpPut("password")]
        public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordDto dto)
        {
            var idUsuario = User.ObtenerIdUsuario();
            if (idUsuario == 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            var actual = dto.PasswordActual ?? string.Empty;
            var nueva = dto.PasswordNueva ?? string.Empty;
            var repetir = dto.RepetirPasswordNueva ?? string.Empty;

            if (actual.Length == 0 || nueva.Length == 0 || repetir.Length == 0)
            {
                return BadRequest(new { mensaje = "Completá todos los datos obligatorios." });
            }

            if (nueva != repetir)
            {
                return BadRequest(new { mensaje = "Las contraseñas nuevas no coinciden." });
            }

            if (nueva == actual)
            {
                return BadRequest(new { mensaje = "La contraseña nueva debe ser distinta de la actual." });
            }

            var errorPassword = PoliticaPassword.Validar(nueva);
            if (errorPassword != null)
            {
                return BadRequest(new { mensaje = errorPassword });
            }

            try
            {
                var datos = await _usuarios.ObtenerPorId(idUsuario);
                if (datos == null || !datos.Estado)
                {
                    return Unauthorized(new { mensaje = "La cuenta no está disponible." });
                }

                var usuario = await _usuarios.ObtenerPorEmail(datos.Email.Trim().ToLowerInvariant());

                if (usuario == null || !PasswordCorrecta(usuario, actual))
                {
                    return BadRequest(new { mensaje = "La contraseña actual no es correcta." });
                }

                var hash = _passwordHasher.HashPassword(usuario, nueva);

                var error = await _usuarios.CambiarPassword(idUsuario, hash);
                if (error != null)
                {
                    return BadRequest(new { mensaje = error });
                }

                var sesion = await EmitirSesionAsync(usuario);
                return Ok(sesion);
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo cambiar la contraseña por un problema con la base de datos." });
            }
        }

       
        private async Task<AuthResponseDto> EmitirSesionAsync(Usuario usuario)
        {
            var (accessToken, expiraAccessUtc) = _jwt.CrearAccessToken(usuario);

            var refreshToken = _jwt.GenerarRefreshToken();
            var expiraRefreshUtc = DateTime.UtcNow.AddDays(_jwt.DiasRefreshToken);

            await _usuarios.GuardarRefreshToken(
                usuario.IdUsuario,
                _jwt.CalcularHash(refreshToken),
                expiraRefreshUtc);

            EscribirCookieRefresh(refreshToken, expiraRefreshUtc);

            return new AuthResponseDto
            {
                AccessToken = accessToken,
                ExpiraEnUtc = expiraAccessUtc,
                Usuario = ConstruirUsuarioSesion(usuario)
            };
        }

        private static UsuarioSesionDto ConstruirUsuarioSesion(Usuario usuario)
        {
            return new UsuarioSesionDto
            {
                IdUsuario = usuario.IdUsuario,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                Email = usuario.Email,
                Rol = RolesUsuario.DesdeBase(usuario.Rol)
            };
        }

        private void EscribirCookieRefresh(string refreshToken, DateTime expiraUtc)
        {
            Response.Cookies.Append(NombreCookieRefresh, refreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = RutaCookieRefresh,
                Expires = new DateTimeOffset(DateTime.SpecifyKind(expiraUtc, DateTimeKind.Utc))
            });
        }

        private void BorrarCookieRefresh()
        {
            Response.Cookies.Delete(NombreCookieRefresh, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = RutaCookieRefresh
            });
        }

        private bool PasswordCorrecta(Usuario usuario, string password)
        {
            if (string.IsNullOrWhiteSpace(usuario.Password) ||
                !usuario.Password.StartsWith("AQAAAA", StringComparison.Ordinal))
            {
                return false;
            }

            var resultado = _passwordHasher.VerifyHashedPassword(usuario, usuario.Password, password);
            return resultado != PasswordVerificationResult.Failed;
        }

        private static bool EmailValido(string email)
        {
            try
            {
                var direccion = new MailAddress(email);
                return direccion.Address == email;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static bool CodigosIguales(string ingresado, string esperado)
        {
            var a = SHA256.HashData(Encoding.UTF8.GetBytes(ingresado));
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(esperado));
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
