namespace LIBRERIA_M.Models.Auth
{
    
    public class Usuario
    {
        public int IdUsuario { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string Rol { get; set; } = string.Empty;

        public bool Estado { get; set; }

        public DateTime FechaAlta { get; set; }
    }
}
