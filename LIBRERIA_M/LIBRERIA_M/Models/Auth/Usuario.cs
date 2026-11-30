namespace LIBRERIA_M.Models.Auth
{
    /// Usuario tal como viene de la base de datos (incluye el hash de la contraseña).
    /// IMPORTANTE: esta clase NUNCA se devuelve al navegador. Para eso existe UsuarioSesionDto.
    public class Usuario
    {
        public int IdUsuario { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        /// Hash de la contraseña (empieza con AQAAAA). Nunca la contraseña en texto plano.
        public string Password { get; set; } = string.Empty;

        /// Valor tal cual está en la base: "Dueña" o "Empleado".
        public string Rol { get; set; } = string.Empty;

        public bool Estado { get; set; }

        public DateTime FechaAlta { get; set; }
    }
}
