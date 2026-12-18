namespace LIBRERIA_M.Models.Auth
{
    public class RefreshTokenRegistro
    {
        public long IdRefreshToken { get; set; }

        public int IdUsuario { get; set; }

        public DateTime FechaCreacion { get; set; }

        public DateTime FechaExpiracion { get; set; }

        public bool Revocado { get; set; }
    }
}
