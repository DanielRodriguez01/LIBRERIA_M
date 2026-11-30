namespace LIBRERIA_M.Client.Models.Auth
{
    /// Datos que se envían al iniciar sesión. El "usuario" es el correo electrónico.
    public class LoginDto
    {
        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
