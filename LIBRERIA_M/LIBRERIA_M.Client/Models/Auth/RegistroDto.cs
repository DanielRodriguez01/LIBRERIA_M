namespace LIBRERIA_M.Client.Models.Auth
{
    /// Datos que se envían al registrarse.
    /// El rol NO lo elige quien se registra: TipoCuenta solo se acepta si el
    /// CodigoAutorizacion coincide con el código secreto de ese tipo de cuenta.
    public class RegistroDto
    {
        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        /// "DUENA" o "EMPLEADA".
        public string TipoCuenta { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string RepetirPassword { get; set; } = string.Empty;

        public string CodigoAutorizacion { get; set; } = string.Empty;
    }
}
