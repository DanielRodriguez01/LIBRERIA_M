namespace LIBRERIA_M.Client.Models.Auth
{
    /// Copia en el Client del DTO del servidor: datos de una persona para la administración de usuarios.
    /// Nunca incluye la contraseña. El rol viaja como "Duena" o "Empleada" (RolesUsuario).
    public class UsuarioAdminDto
    {
        public int IdUsuario { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string Rol { get; set; } = string.Empty;

        public bool Estado { get; set; }

        public DateTime FechaAlta { get; set; }
    }
}
