namespace LIBRERIA_M.Client.Models.Clientes
{
    // Notas de un cliente. Se usa para leerlas (GET) y para guardarlas (PUT).
    // El máximo es de 2000 caracteres (la pantalla lo limita y la base de datos lo vuelve a validar).
    public class ClienteNotasDto
    {
        public int IdCliente { get; set; }

        public string? Notas { get; set; }
    }
}
