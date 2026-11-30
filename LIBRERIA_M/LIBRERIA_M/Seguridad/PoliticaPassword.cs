namespace LIBRERIA_M.Seguridad
{
    /// Política de contraseña única del sistema. La usan el registro, el cambio de la propia
    /// contraseña y el restablecimiento hecho por la Dueña, para que la regla sea siempre la misma.
    public static class PoliticaPassword
    {
        public const int LargoMinimo = 8;
        public const int LargoMaximo = 100;

        /// Devuelve null si la contraseña cumple la política, o el mensaje para mostrarle a la persona.
        /// Regla: mínimo 8 caracteres, máximo 100, con al menos una mayúscula y una minúscula.
        public static string? Validar(string password)
        {
            if (password.Length < LargoMinimo)
            {
                return "La contraseña debe tener al menos 8 caracteres.";
            }

            if (password.Length > LargoMaximo)
            {
                return "La contraseña no puede superar los 100 caracteres.";
            }

            if (!password.Any(char.IsUpper))
            {
                return "La contraseña debe incluir al menos una letra mayúscula.";
            }

            if (!password.Any(char.IsLower))
            {
                return "La contraseña debe incluir al menos una letra minúscula.";
            }

            return null;
        }
    }
}
