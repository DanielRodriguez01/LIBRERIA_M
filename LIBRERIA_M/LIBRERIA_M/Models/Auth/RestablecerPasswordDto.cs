namespace LIBRERIA_M.Models.Auth
{
    /// La Dueña define una contraseña nueva para otra persona (restablecer).
    public class RestablecerPasswordDto
    {
        public string PasswordNueva { get; set; } = string.Empty;

        public string RepetirPasswordNueva { get; set; } = string.Empty;
    }
}
