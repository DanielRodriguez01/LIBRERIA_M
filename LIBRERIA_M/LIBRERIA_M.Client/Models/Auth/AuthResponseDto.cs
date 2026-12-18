namespace LIBRERIA_M.Client.Models.Auth
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;

        public DateTime ExpiraEnUtc { get; set; }

        public UsuarioSesionDto Usuario { get; set; } = new UsuarioSesionDto();
    }
}
