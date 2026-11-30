namespace LIBRERIA_M.Models.Auth
{
    /// Datos de una persona para la pantalla de administración de usuarios (solo Dueña).
    /// NUNCA incluye la contraseña. El rol viaja con el código del sistema ("Duena" o "Empleada").
    public class UsuarioAdminDto
    {
        public int IdUsuario { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        /// "Duena" o "Empleada" (constantes de RolesUsuario).
        public string Rol { get; set; } = string.Empty;

        public bool Estado { get; set; }

        public DateTime FechaAlta { get; set; }
    }
}
