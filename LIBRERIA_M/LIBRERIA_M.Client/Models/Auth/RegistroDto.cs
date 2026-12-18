namespace LIBRERIA_M.Client.Models.Auth
{
    public class RegistroDto
    {
        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string TipoCuenta { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string RepetirPassword { get; set; } = string.Empty;

        public string CodigoAutorizacion { get; set; } = string.Empty;
    }
}
