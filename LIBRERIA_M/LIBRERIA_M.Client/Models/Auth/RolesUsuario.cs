namespace LIBRERIA_M.Client.Models.Auth
{
    /// Roles del sistema (sin la letra Ñ, igual que en el servidor).
    /// Se usan así: <AuthorizeView Roles="@RolesUsuario.Duena"> o @attribute [Authorize(Roles = RolesUsuario.Duena)]
    public static class RolesUsuario
    {
        public const string Duena = "Duena";
        public const string Empleada = "Empleada";
    }
}
