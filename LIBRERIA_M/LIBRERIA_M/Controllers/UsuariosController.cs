using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Repositories.Usuarios;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Controllers
{
    /// Administración de usuarios: SOLO la Dueña (CU04 a CU06).
    /// Si la Empleada llama a cualquier endpoint de este controlador, la API responde 403.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = RolesUsuario.Duena)]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarios;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuariosController(IUsuarioRepository usuarios, IPasswordHasher<Usuario> passwordHasher)
        {
            _usuarios = usuarios;
            _passwordHasher = passwordHasher;
        }

        // ==========================================
        // 1. CONSULTAS
        // ==========================================

        /// Todas las personas (activas e inactivas). Nunca incluye contraseñas.
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            try
            {
                var usuarios = await _usuarios.ListarAsync();
                return Ok(usuarios.Select(ConstruirDto).ToList());
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo obtener el listado de usuarios." });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            try
            {
                var usuario = await _usuarios.ObtenerPorIdAsync(id);

                if (usuario == null)
                {
                    return NotFound(new { mensaje = "La persona indicada no existe." });
                }

                return Ok(ConstruirDto(usuario));
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo obtener la persona." });
            }
        }

        // ==========================================
        // 2. MODIFICAR (CU05)
        // ==========================================

        /// Modifica nombre, apellido, correo y rol. La contraseña NO se cambia por acá.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarUsuarioDto dto)
        {
            var idActual = User.ObtenerIdUsuario();
            if (idActual == 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            var nombre = (dto.Nombre ?? string.Empty).Trim();
            var apellido = (dto.Apellido ?? string.Empty).Trim();
            var email = (dto.Email ?? string.Empty).Trim().ToLowerInvariant();

            if (nombre.Length == 0 || apellido.Length == 0 || email.Length == 0)
            {
                return BadRequest(new { mensaje = "Completá todos los datos obligatorios." });
            }

            var tipoCuenta = ConvertirATipoCuenta(dto.Rol);
            if (tipoCuenta == null)
            {
                return BadRequest(new { mensaje = "Elegí un tipo de cuenta válido." });
            }

            try
            {
                // Nadie puede cambiarse a sí misma el tipo de cuenta: su sesión actual seguiría con el rol viejo.
                if (id == idActual)
                {
                    var actual = await _usuarios.ObtenerPorIdAsync(id);

                    if (actual != null && ConvertirATipoCuenta(RolesUsuario.DesdeBase(actual.Rol)) != tipoCuenta)
                    {
                        return BadRequest(new { mensaje = "No podés cambiar tu propio tipo de cuenta." });
                    }
                }

                var (usuario, error) = await _usuarios.ActualizarAsync(id, nombre, apellido, email, tipoCuenta);

                if (usuario == null)
                {
                    return BadRequest(new { mensaje = error ?? "No se pudo actualizar la persona." });
                }

                return Ok(ConstruirDto(usuario));
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo actualizar la persona por un problema con la base de datos." });
            }
        }

        // ==========================================
        // 3. RESTABLECER CONTRASEÑA (CU05)
        // ==========================================

        /// La Dueña define una contraseña nueva para OTRA persona. Se le cierran sus sesiones abiertas.
        /// Para cambiar la propia contraseña existe PUT api/auth/password.
        [HttpPut("{id:int}/password")]
        public async Task<IActionResult> RestablecerPassword(int id, [FromBody] RestablecerPasswordDto dto)
        {
            var idActual = User.ObtenerIdUsuario();
            if (idActual == 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            if (id == idActual)
            {
                return BadRequest(new { mensaje = "Para cambiar tu propia contraseña usá la opción Cambiar contraseña." });
            }

            var nueva = dto.PasswordNueva ?? string.Empty;
            var repetir = dto.RepetirPasswordNueva ?? string.Empty;

            if (nueva.Length == 0 || repetir.Length == 0)
            {
                return BadRequest(new { mensaje = "Completá todos los datos obligatorios." });
            }

            if (nueva != repetir)
            {
                return BadRequest(new { mensaje = "Las contraseñas no coinciden." });
            }

            var errorPassword = PoliticaPassword.Validar(nueva);
            if (errorPassword != null)
            {
                return BadRequest(new { mensaje = errorPassword });
            }

            try
            {
                // Se guarda el hash, nunca la contraseña.
                var hash = _passwordHasher.HashPassword(new Usuario(), nueva);

                var error = await _usuarios.CambiarPasswordAsync(id, hash);

                if (error != null)
                {
                    return BadRequest(new { mensaje = error });
                }

                return Ok(new { mensaje = "La contraseña se restableció correctamente. Se cerraron sus sesiones abiertas." });
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo restablecer la contraseña por un problema con la base de datos." });
            }
        }

        // ==========================================
        // 4. DESACTIVAR Y REACTIVAR (CU06)
        // ==========================================

        /// Baja lógica. La base impide desactivarse a sí misma y dejar el sistema sin Dueña activa.
        [HttpPatch("{id:int}/desactivar")]
        public async Task<IActionResult> Desactivar(int id)
        {
            var idActual = User.ObtenerIdUsuario();
            if (idActual == 0)
            {
                return Unauthorized(new { mensaje = "La sesión no es válida." });
            }

            try
            {
                var (usuario, error) = await _usuarios.DesactivarAsync(id, idActual);

                if (usuario == null)
                {
                    return BadRequest(new { mensaje = error ?? "No se pudo desactivar a la persona." });
                }

                return Ok(ConstruirDto(usuario));
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo desactivar a la persona por un problema con la base de datos." });
            }
        }

        [HttpPatch("{id:int}/reactivar")]
        public async Task<IActionResult> Reactivar(int id)
        {
            try
            {
                var (usuario, error) = await _usuarios.ReactivarAsync(id);

                if (usuario == null)
                {
                    return BadRequest(new { mensaje = error ?? "No se pudo reactivar a la persona." });
                }

                return Ok(ConstruirDto(usuario));
            }
            catch (SqlException)
            {
                return StatusCode(500, new { mensaje = "No se pudo reactivar a la persona por un problema con la base de datos." });
            }
        }

        // ==========================================
        // MÉTODOS AUXILIARES
        // ==========================================

        private static UsuarioAdminDto ConstruirDto(Usuario usuario)
        {
            return new UsuarioAdminDto
            {
                IdUsuario = usuario.IdUsuario,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                Email = usuario.Email,
                Rol = RolesUsuario.DesdeBase(usuario.Rol),
                Estado = usuario.Estado,
                FechaAlta = usuario.FechaAlta
            };
        }

        /// Convierte el rol del código ("Duena" o "Empleada") al tipo de cuenta que reciben los
        /// procedimientos ("DUENA" o "EMPLEADA"). Devuelve null si no es ninguno de los dos.
        private static string? ConvertirATipoCuenta(string? rol)
        {
            var valor = (rol ?? string.Empty).Trim();

            if (valor.Equals(RolesUsuario.Duena, StringComparison.OrdinalIgnoreCase))
            {
                return "DUENA";
            }

            if (valor.Equals(RolesUsuario.Empleada, StringComparison.OrdinalIgnoreCase))
            {
                return "EMPLEADA";
            }

            return null;
        }
    }
}
