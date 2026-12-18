namespace LIBRERIA_M.Models.Auth
{
    public static class RolesUsuario
    {
        public const string Duena = "Duena";
        public const string Empleada = "Empleada";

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
