namespace LIBRERIA_M.Seguridad
{
    
    public static class PoliticaPassword
    {
        public const int LargoMinimo = 8;
        public const int LargoMaximo = 100;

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
