using LIBRERIA_M.Models.Auth;

namespace LIBRERIA_M.Repositories.Usuarios
{
    public interface IUsuarioRepository
    {
        // 1. Consultas
        Task<Usuario?> ObtenerPorEmailAsync(string email);
        Task<Usuario?> ObtenerPorIdAsync(int idUsuario);

        // Todos los usuarios (activos e inactivos), SIN contraseña. Solo para la administración (Dueña).
        Task<List<Usuario>> ListarAsync();

        // 2. Registro
        // Devuelve el usuario creado, o un mensaje de error para mostrarle a la persona.
        Task<(Usuario? Usuario, string? Error)> RegistrarAsync(
            string nombre, string apellido, string email, string passwordHash, string tipoCuenta);

        // 3. Administración de usuarios (Paso 7)
        // tipoCuenta: "DUENA" o "EMPLEADA". Devuelven el usuario resultante o un mensaje de error.
        Task<(Usuario? Usuario, string? Error)> ActualizarAsync(
            int idUsuario, string nombre, string apellido, string email, string tipoCuenta);

        // idUsuarioEjecutor: quién hace la acción (sale del token). Revoca las sesiones de la persona.
        Task<(Usuario? Usuario, string? Error)> DesactivarAsync(int idUsuario, int idUsuarioEjecutor);

        Task<(Usuario? Usuario, string? Error)> ReactivarAsync(int idUsuario);

        // Guarda el HASH de la contraseña nueva y revoca las sesiones de esa persona.
        // Devuelve null si salió bien, o el mensaje de error.
        Task<string?> CambiarPasswordAsync(int idUsuario, string passwordHash);

        // 4. Refresh tokens (en la base solo se guarda el HASH del token)
        Task GuardarRefreshTokenAsync(int idUsuario, string tokenHash, DateTime fechaExpiracion);
        Task<RefreshTokenRegistro?> ObtenerRefreshTokenAsync(string tokenHash);
        Task RevocarRefreshTokenAsync(string tokenHash);
        Task RevocarTodosDelUsuarioAsync(int idUsuario);
    }
}
