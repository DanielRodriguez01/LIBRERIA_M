namespace LIBRERIA_M.Models.Auth
{
    /// Fila que devuelve sp_ObtenerRefreshToken. Nunca contiene el token real, solo se conoce su hash.
    public class RefreshTokenRegistro
    {
        public long IdRefreshToken { get; set; }

        public int IdUsuario { get; set; }

        public DateTime FechaCreacion { get; set; }

        /// Se guarda y se interpreta en UTC.
        public DateTime FechaExpiracion { get; set; }

        public bool Revocado { get; set; }
    }
}
