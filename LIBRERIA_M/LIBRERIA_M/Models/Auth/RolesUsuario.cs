namespace LIBRERIA_M.Models.Auth
{
    /// Roles que usa el código (sin la letra Ñ, para evitar problemas de codificación).
    public static class RolesUsuario
    {
        public const string Duena = "Duena";
        public const string Empleada = "Empleada";

        /// Convierte el valor guardado en la base ("Dueña" o "Empleado") en el rol del código.
        /// Regla: si empieza con "Du" es Duena; cualquier otro valor es Empleada.
        /// (No se compara la Ñ a propósito.)
        public static string DesdeBase(string? rolEnBase)
        {
            if (!string.IsNullOrWhiteSpace(rolEnBase) &&
                rolEnBase.Trim().StartsWith("Du", StringComparison.OrdinalIgnoreCase))
            {
                return Duena;
            }

            return Empleada;
        }
    }
}
