using LIBRERIA_M.Models.Auth;

namespace LIBRERIA_M.Repositories.Usuarios
{
    public interface IUsuarioRepository
    {
        Task<Usuario?> ObtenerPorEmail(string email);
        Task<Usuario?> ObtenerPorId(int idUsuario);
        Task<List<Usuario>> Listar();

        Task<(Usuario? Usuario, string? Error)> Registrar(
            string nombre, string apellido, string email, string passwordHash, string tipoCuenta);
        Task<(Usuario? Usuario, string? Error)> Actualizar(
            int idUsuario, string nombre, string apellido, string email, string tipoCuenta);

        Task<(Usuario? Usuario, string? Error)> Desactivar(int idUsuario, int idUsuarioEjecutor);

        Task<(Usuario? Usuario, string? Error)> Reactivar(int idUsuario);
        Task<string?> CambiarPassword(int idUsuario, string passwordHash);
        Task GuardarRefreshToken(int idUsuario, string tokenHash, DateTime fechaExpiracion);
        Task<RefreshTokenRegistro?> ObtenerRefreshToken(string tokenHash);
        Task RevocarRefreshToken(string tokenHash);
        Task RevocarTodosDelUsuario(int idUsuario);
    }
}
