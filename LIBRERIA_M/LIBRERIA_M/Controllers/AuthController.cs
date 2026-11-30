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

        // Hash "de mentira": cuando el correo no existe se verifica igual una contraseña contra este hash,
        // así la respuesta tarda lo mismo y no se puede descubrir qué correos están registrados.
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

        // ==========================================
        // 1. INICIAR SESIÓN
        // ==========================================

        /// Verifica correo y contraseña. Devuelve el JWT y deja el refresh token en una cookie HttpOnly.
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
                var usuario = await _usuarios.ObtenerPorEmailAsync(email);

                if (usuario == null)
                {
                    _passwordHasher.VerifyHashedPassword(new Usuario(), HashFicticio, dto.Password);
                    return Unauthorized(new { mensaje = MensajeCredencialesInvalidas });
                }

                // Mensaje genérico a propósito: no se revela si el correo existe, si está desactivado
                // o si lo que falló fue la contraseña.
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

        // ==========================================
        // 2. REGISTRO
        // ==========================================

        /// Crea una cuenta. El rol lo define el código de autorización, no la persona que se registra.
        /// No inicia sesión: la pantalla vuelve al login.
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

            // Código de autorización según el tipo de cuenta (se configura en appsettings, sección Registro).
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

            // Se guarda el hash, nunca la contraseña.
            var hash = _passwordHasher.HashPassword(new Usuario { Email = email }, password);

            var (usuario, error) = await _usuarios.RegistrarAsync(nombre, apellido, email, hash, tipoCuenta);

            if (usuario == null)
            {
                return BadRequest(new { mensaje = error ?? "No se pudo completar el registro." });
            }

            return Ok(new { mensaje = "Cuenta creada correctamente. Ya podés iniciar sesión." });
        }

        // ==========================================
        // 3. RENOVAR SESIÓN
        // ==========================================

        /// Lee el refresh token de la cookie, lo valida, lo reemplaza por uno nuevo (rotación)
        /// y devuelve un JWT nuevo.
        /// Si NO hay cookie (la persona todavía no inició sesión) responde 204 sin contenido:
        /// no es un error, simplemente no hay sesión que renovar. El 401 queda reservado
        /// para cookies inválidas, vencidas o ya usadas.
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
                var registro = await _usuarios.ObtenerRefreshTokenAsync(hash);

                if (registro == null)
                {
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión no es válida. Iniciá sesión nuevamente." });
                }

                // Si se presenta un token que ya fue usado (revocado), puede haber sido robado:
                // se cierran TODAS las sesiones de ese usuario.
                if (registro.Revocado)
                {
                    await _usuarios.RevocarTodosDelUsuarioAsync(registro.IdUsuario);
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión ya no es válida. Iniciá sesión nuevamente." });
                }

                var venceUtc = DateTime.SpecifyKind(registro.FechaExpiracion, DateTimeKind.Utc);
                if (venceUtc <= DateTime.UtcNow)
                {
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La sesión venció. Iniciá sesión nuevamente." });
                }

                var usuario = await _usuarios.ObtenerPorIdAsync(registro.IdUsuario);
                if (usuario == null || !usuario.Estado)
                {
                    await _usuarios.RevocarRefreshTokenAsync(hash);
                    BorrarCookieRefresh();
                    return Unauthorized(new { mensaje = "La cuenta no está disponible." });
                }

                // Rotación: el token usado queda revocado y se emite uno nuevo.
                await _usuarios.RevocarRefreshTokenAsync(hash);
                var sesion = await EmitirSesionAsync(usuario);
                return Ok(sesion);
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo renovar la sesión por un problema con la base de datos." });
            }
        }

        // ==========================================
        // 4. CERRAR SESIÓN
        // ==========================================

        /// Revoca el refresh token de la cookie y borra la cookie.
        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies[NombreCookieRefresh];

            try
            {
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    await _usuarios.RevocarRefreshTokenAsync(_jwt.CalcularHash(refreshToken));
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

        // ==========================================
        // 5. DATOS DE LA SESIÓN
        // ==========================================

        /// Devuelve los datos de la persona que tiene la sesión iniciada (requiere el JWT).
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var idTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idTexto, out var idUsuario))
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            var usuario = await _usuarios.ObtenerPorIdAsync(idUsuario);

            if (usuario == null || !usuario.Estado)
            {
                return Unauthorized(new { mensaje = "La cuenta no está disponible." });
            }

            return Ok(ConstruirUsuarioSesion(usuario));
        }

        // ==========================================
        // 6. CAMBIAR LA PROPIA CONTRASEÑA (CU03)
        // ==========================================

        /// La persona con la sesión iniciada (Dueña o Empleada) cambia SU contraseña.
        /// Pide la contraseña actual y la verifica. Al cambiarla se cierran todas sus sesiones
        /// y se emite una sesión nueva para este navegador (se devuelve igual que en el login).
        /// Los errores de datos responden 400 (no 401) para que la pantalla no intente renovar la sesión.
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
                // sp_ObtenerUsuarioPorId no trae la contraseña: se obtiene el correo y luego el usuario con su hash.
                var datos = await _usuarios.ObtenerPorIdAsync(idUsuario);
                if (datos == null || !datos.Estado)
                {
                    return Unauthorized(new { mensaje = "La cuenta no está disponible." });
                }

                var usuario = await _usuarios.ObtenerPorEmailAsync(datos.Email.Trim().ToLowerInvariant());

                if (usuario == null || !PasswordCorrecta(usuario, actual))
                {
                    return BadRequest(new { mensaje = "La contraseña actual no es correcta." });
                }

                // Se guarda el hash, nunca la contraseña. El procedimiento revoca todas las sesiones.
                var hash = _passwordHasher.HashPassword(usuario, nueva);

                var error = await _usuarios.CambiarPasswordAsync(idUsuario, hash);
                if (error != null)
                {
                    return BadRequest(new { mensaje = error });
                }

                // Sesión nueva para este navegador (las demás quedaron cerradas).
                var sesion = await EmitirSesionAsync(usuario);
                return Ok(sesion);
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo cambiar la contraseña por un problema con la base de datos." });
            }
        }

        // ==========================================
        // MÉTODOS AUXILIARES
        // ==========================================

        /// Crea el JWT y el refresh token, guarda el hash del refresh token y escribe la cookie.
        private async Task<AuthResponseDto> EmitirSesionAsync(Usuario usuario)
        {
            var (accessToken, expiraAccessUtc) = _jwt.CrearAccessToken(usuario);

            var refreshToken = _jwt.GenerarRefreshToken();
            var expiraRefreshUtc = DateTime.UtcNow.AddDays(_jwt.DiasRefreshToken);

            await _usuarios.GuardarRefreshTokenAsync(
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

        /// La cookie no puede leerse desde JavaScript (HttpOnly), solo viaja por HTTPS (Secure),
        /// solo se envía desde el mismo sitio (Strict) y solo a las rutas /api/auth.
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

        /// Verifica la contraseña contra el hash guardado.
        private bool PasswordCorrecta(Usuario usuario, string password)
        {
            // Las cuentas viejas con la contraseña sin cifrar no pueden iniciar sesión:
            // primero hay que "reclamarlas" registrándose con ese correo.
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

        /// Compara dos códigos en tiempo constante (se comparan sus hashes), para que el tiempo
        /// de respuesta no permita ir adivinando el código letra por letra.
        private static bool CodigosIguales(string ingresado, string esperado)
        {
            var a = SHA256.HashData(Encoding.UTF8.GetBytes(ingresado));
            var b = SHA256.HashData(Encoding.UTF8.GetBytes(esperado));
            return CryptographicOperations.FixedTimeEquals(a, b);
        }
    }
}
