namespace LIBRERIA_M.Client.Models.Auth
{
    /// La Dueña define una contraseña nueva para otra persona.
    public class RestablecerPasswordDto
    {
        public string PasswordNueva { get; set; } = string.Empty;

        public string RepetirPasswordNueva { get; set; } = string.Empty;
    }
}
