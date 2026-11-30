namespace LIBRERIA_M.Models.Auth
{
    /// Cambio de la PROPIA contraseña (lo pueden hacer la Dueña y la Empleada).
    public class CambiarPasswordDto
    {
        public string PasswordActual { get; set; } = string.Empty;

        public string PasswordNueva { get; set; } = string.Empty;

        public string RepetirPasswordNueva { get; set; } = string.Empty;
    }
}
