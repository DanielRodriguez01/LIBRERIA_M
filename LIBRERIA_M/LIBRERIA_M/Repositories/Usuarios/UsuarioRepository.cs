using System.Data;
using Dapper;
using LIBRERIA_M.Data;
using LIBRERIA_M.Models.Auth;
using Microsoft.Data.SqlClient;

namespace LIBRERIA_M.Repositories.Usuarios
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly SqlConnectionFactory _connectionFactory;

        public UsuarioRepository(SqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        // ==========================================
        // 1. CONSULTAS
        // ==========================================

        /// Devuelve el usuario con su hash de contraseña (solo lo usa la API para verificar el login).
        public async Task<Usuario?> ObtenerPorEmailAsync(string email)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<Usuario>(
                "sp_ObtenerUsuarioPorEmail",
                new { Email = email },
                commandType: CommandType.StoredProcedure);
        }

        /// Devuelve el usuario SIN contraseña (el procedimiento no la incluye).
        public async Task<Usuario?> ObtenerPorIdAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<Usuario>(
                "sp_ObtenerUsuarioPorId",
                new { IdUsuario = idUsuario },
                commandType: CommandType.StoredProcedure);
        }

        /// Todos los usuarios (activos e inactivos), SIN contraseña.
        public async Task<List<Usuario>> ListarAsync()
        {
            using var connection = _connectionFactory.CreateConnection();

            var usuarios = await connection.QueryAsync<Usuario>(
                "sp_ListarUsuarios",
                commandType: CommandType.StoredProcedure);

            return usuarios.ToList();
        }

        // ==========================================
        // 2. REGISTRO
        // ==========================================

        public async Task<(Usuario? Usuario, string? Error)> RegistrarAsync(
            string nombre, string apellido, string email, string passwordHash, string tipoCuenta)
        {
            using var connection = _connectionFactory.CreateConnection();

            try
            {
                var usuario = await connection.QueryFirstOrDefaultAsync<Usuario>(
                    "sp_RegistrarUsuario",
                    new
                    {
                        Nombre = nombre,
                        Apellido = apellido,
                        Email = email,
                        PasswordHash = passwordHash,
                        TipoCuenta = tipoCuenta
                    },
                    commandType: CommandType.StoredProcedure);

                if (usuario == null)
                {
                    return (null, "No se pudo completar el registro.");
                }

                return (usuario, null);
            }
            catch (SqlException ex)
            {
                return (null, TraducirErrorRegistro(ex));
            }
        }

        /// Traduce los errores propios del procedimiento (THROW 51101 a 51105)
        /// y los de clave duplicada (2627 y 2601) a mensajes para la persona.
        private static string TraducirErrorRegistro(SqlException ex)
        {
            return ex.Number switch
            {
                51101 => "Completá todos los datos obligatorios.",
                51102 => "El tipo de cuenta no es válido.",
                51103 => "El correo electrónico no es válido.",
                51104 => "Ya existe una cuenta registrada con ese correo electrónico.",
                51105 => "Ese correo electrónico pertenece a una cuenta de otro tipo.",
                2627 or 2601 => "Ya existe una cuenta registrada con ese correo electrónico.",
                _ => "No se pudo completar el registro. Intentá nuevamente."
            };
        }

        // ==========================================
        // 3. ADMINISTRACIÓN DE USUARIOS (Paso 7)
        // ==========================================

        /// Modifica nombre, apellido, correo y rol. La contraseña NO se toca.
        public async Task<(Usuario? Usuario, string? Error)> ActualizarAsync(
            int idUsuario, string nombre, string apellido, string email, string tipoCuenta)
        {
            using var connection = _connectionFactory.CreateConnection();

            try
            {
                var usuario = await connection.QueryFirstOrDefaultAsync<Usuario>(
                    "sp_ActualizarUsuario",
                    new
                    {
                        IdUsuario = idUsuario,
                        Nombre = nombre,
                        Apellido = apellido,
                        Email = email,
                        TipoCuenta = tipoCuenta
                    },
                    commandType: CommandType.StoredProcedure);

                if (usuario == null)
                {
                    return (null, "No se pudo actualizar la persona.");
                }

                return (usuario, null);
            }
            catch (SqlException ex)
            {
                return (null, TraducirErrorAdministracion(ex));
            }
        }

        /// Baja lógica. El procedimiento impide desactivarse a sí misma y dejar el sistema sin Dueña activa,
        /// y revoca todos los refresh tokens de la persona.
        public async Task<(Usuario? Usuario, string? Error)> DesactivarAsync(int idUsuario, int idUsuarioEjecutor)
        {
            using var connection = _connectionFactory.CreateConnection();

            try
            {
                var usuario = await connection.QueryFirstOrDefaultAsync<Usuario>(
                    "sp_DesactivarUsuario",
                    new
                    {
                        IdUsuario = idUsuario,
                        IdUsuarioEjecutor = idUsuarioEjecutor
                    },
                    commandType: CommandType.StoredProcedure);

                if (usuario == null)
                {
                    return (null, "No se pudo desactivar a la persona.");
                }

                return (usuario, null);
            }
            catch (SqlException ex)
            {
                return (null, TraducirErrorAdministracion(ex));
            }
        }

        public async Task<(Usuario? Usuario, string? Error)> ReactivarAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();

            try
            {
                var usuario = await connection.QueryFirstOrDefaultAsync<Usuario>(
                    "sp_ReactivarUsuario",
                    new { IdUsuario = idUsuario },
                    commandType: CommandType.StoredProcedure);

                if (usuario == null)
                {
                    return (null, "No se pudo reactivar a la persona.");
                }

                return (usuario, null);
            }
            catch (SqlException ex)
            {
                return (null, TraducirErrorAdministracion(ex));
            }
        }

        /// Guarda el hash de la contraseña nueva (el procedimiento rechaza todo lo que no sea un hash)
        /// y revoca los refresh tokens de esa persona. Devuelve null si salió bien.
        public async Task<string?> CambiarPasswordAsync(int idUsuario, string passwordHash)
        {
            using var connection = _connectionFactory.CreateConnection();

            try
            {
                await connection.ExecuteAsync(
                    "sp_CambiarPassword",
                    new
                    {
                        IdUsuario = idUsuario,
                        PasswordHash = passwordHash
                    },
                    commandType: CommandType.StoredProcedure);

                return null;
            }
            catch (SqlException ex)
            {
                return TraducirErrorAdministracion(ex);
            }
        }

        /// Traduce los errores propios de los procedimientos de administración
        /// (THROW 51101 a 51104 y 51106 a 51110) y los de clave duplicada (2627 y 2601).
        private static string TraducirErrorAdministracion(SqlException ex)
        {
            return ex.Number switch
            {
                51101 => "Completá todos los datos obligatorios.",
                51102 => "El tipo de cuenta no es válido.",
                51103 => "El correo electrónico no es válido.",
                51104 => "Ya existe una cuenta registrada con ese correo electrónico.",
                51106 => "La persona indicada no existe.",
                51107 => "No podés desactivar tu propia cuenta.",
                51108 => "El sistema debe tener al menos una Dueña activa.",
                51109 => "La contraseña no tiene el formato esperado. Intentá nuevamente.",
                51110 => "La persona no existe o está desactivada.",
                2627 or 2601 => "Ya existe una cuenta registrada con ese correo electrónico.",
                _ => "No se pudo completar la operación. Intentá nuevamente."
            };
        }

        // ==========================================
        // 4. REFRESH TOKENS
        // ==========================================

        /// Guarda el hash del token. El procedimiento valida que el usuario exista y esté activo
        /// (si no, lanza el error 51110) y borra los tokens vencidos de ese usuario.
        public async Task GuardarRefreshTokenAsync(int idUsuario, string tokenHash, DateTime fechaExpiracion)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_GuardarRefreshToken",
                new
                {
                    IdUsuario = idUsuario,
                    TokenHash = tokenHash,
                    FechaExpiracion = fechaExpiracion
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<RefreshTokenRegistro?> ObtenerRefreshTokenAsync(string tokenHash)
        {
            using var connection = _connectionFactory.CreateConnection();

            return await connection.QueryFirstOrDefaultAsync<RefreshTokenRegistro>(
                "sp_ObtenerRefreshToken",
                new { TokenHash = tokenHash },
                commandType: CommandType.StoredProcedure);
        }

        public async Task RevocarRefreshTokenAsync(string tokenHash)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_RevocarRefreshToken",
                new { TokenHash = tokenHash },
                commandType: CommandType.StoredProcedure);
        }

        public async Task RevocarTodosDelUsuarioAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();

            await connection.ExecuteAsync(
                "sp_RevocarRefreshTokensUsuario",
                new { IdUsuario = idUsuario },
                commandType: CommandType.StoredProcedure);
        }
    }
}
