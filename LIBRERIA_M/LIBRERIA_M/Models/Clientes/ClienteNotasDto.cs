namespace LIBRERIA_M.Models.Clientes
{
    // Notas de un cliente. Se usa para leerlas (GET) y para guardarlas (PUT).
    // El largo máximo (2000 caracteres) lo valida sp_ActualizarNotasCliente
    // y el controlador devuelve su mensaje tal cual.
    public class ClienteNotasDto
    {
        public int IdCliente { get; set; }

        public string? Notas { get; set; }
    }
}
