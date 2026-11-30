namespace LIBRERIA_M.Client.Models.Auth
{
    /// Respuesta de login y refresh. El refresh token NO viaja acá: va en una cookie HttpOnly.
    public class AuthResponseDto
    {
        /// JWT de vida corta (15 minutos). Se guarda solo en memoria.
        public string AccessToken { get; set; } = string.Empty;

        /// Fecha y hora (UTC) en que vence el AccessToken.
        public DateTime ExpiraEnUtc { get; set; }

        public UsuarioSesionDto Usuario { get; set; } = new UsuarioSesionDto();
    }
}
