namespace LIBRERIA_M.Models.Auth
{
    /// Datos que la Dueña puede modificar de otra persona. La contraseña NO se cambia por acá.
    public class ActualizarUsuarioDto
    {
        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        /// "Duena" o "Empleada" (constantes de RolesUsuario).
        public string Rol { get; set; } = string.Empty;
    }
}
