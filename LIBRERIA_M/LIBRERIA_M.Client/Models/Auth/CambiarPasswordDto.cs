namespace LIBRERIA_M.Client.Models.Auth
{
    /// Cambio de la PROPIA contraseña (Dueña y Empleada).
    public class CambiarPasswordDto
    {
        public string PasswordActual { get; set; } = string.Empty;

        public string PasswordNueva { get; set; } = string.Empty;

        public string RepetirPasswordNueva { get; set; } = string.Empty;
    }
}
