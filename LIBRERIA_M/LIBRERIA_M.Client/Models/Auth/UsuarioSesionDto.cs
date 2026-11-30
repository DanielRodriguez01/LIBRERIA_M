namespace LIBRERIA_M.Client.Models.Auth
{
    /// Datos del usuario que devuelve el servidor (sin contraseña).
    public class UsuarioSesionDto
    {
        public int IdUsuario { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        /// "Duena" o "Empleada" (ver RolesUsuario).
        public string Rol { get; set; } = string.Empty;
    }
}
