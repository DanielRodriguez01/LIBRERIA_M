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

       
        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            try
            {
                var usuarios = await _usuarios.Listar();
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
                var usuario = await _usuarios.ObtenerPorId(id);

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
                if (id == idActual)
                {
                    var actual = await _usuarios.ObtenerPorId(id);

                    if (actual != null && ConvertirATipoCuenta(RolesUsuario.DesdeBase(actual.Rol)) != tipoCuenta)
                    {
                        return BadRequest(new { mensaje = "No podés cambiar tu propio tipo de cuenta." });
                    }
                }

                var (usuario, error) = await _usuarios.Actualizar(id, nombre, apellido, email, tipoCuenta);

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
                var hash = _passwordHasher.HashPassword(new Usuario(), nueva);

                var error = await _usuarios.CambiarPassword(id, hash);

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
                var (usuario, error) = await _usuarios.Desactivar(id, idActual);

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
                var (usuario, error) = await _usuarios.Reactivar(id);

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
