using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LIBRERIA_M.Client.Models.Clientes;

namespace LIBRERIA_M.Client.Services
{
    public class ClienteService
    {
        private readonly HttpClient _http;

        public ClienteService(HttpClient http)
        {
            _http = http;
        }


        public async Task<List<ClienteDto>> ObtenerClientes()
        {
            var clientes = await _http.GetFromJsonAsync<List<ClienteDto>>("api/clientes");
            return clientes ?? new List<ClienteDto>();
        }

        public async Task<List<ClienteDto>> ObtenerClientesAlDia()
        {
            var clientes = await _http.GetFromJsonAsync<List<ClienteDto>>("api/clientes/al-dia");
            return clientes ?? new List<ClienteDto>();
        }

        public async Task<List<ClienteDto>> ObtenerClientesConDeuda()
        {
            var clientes = await _http.GetFromJsonAsync<List<ClienteDto>>("api/clientes/con-deuda");
            return clientes ?? new List<ClienteDto>();
        }

        public async Task<List<ClienteDto>> ObtenerClientesDesactivados()
        {
            var clientes = await _http.GetFromJsonAsync<List<ClienteDto>>("api/clientes/desactivados");
            return clientes ?? new List<ClienteDto>();
        }

        public async Task<List<ClienteDto>> BuscarClientes(string? texto)
        {
            var clientes = await _http.GetFromJsonAsync<List<ClienteDto>>($"api/clientes/buscar?texto={Uri.EscapeDataString(texto ?? string.Empty)}");
            return clientes ?? new List<ClienteDto>();
        }

        public async Task<ClienteDto?> ObtenerPorId(int idCliente)
        {
            return await _http.GetFromJsonAsync<ClienteDto>($"api/clientes/{idCliente}");
        }


        public async Task CrearCliente(ClienteDto cliente)
        {
            var response = await _http.PostAsJsonAsync("api/clientes", cliente);
            await ProcesarRespuestaError(response);
        }

        public async Task ActualizarCliente(ClienteDto cliente)
        {
            var response = await _http.PutAsJsonAsync($"api/clientes/{cliente.IdCliente}", cliente);
            await ProcesarRespuestaError(response);
        }

        public async Task DesactivarCliente(int idCliente)
        {
            var response = await _http.DeleteAsync($"api/clientes/{idCliente}");
            await ProcesarRespuestaError(response);
        }

        public async Task ReactivarCliente(int idCliente)
        {
            var response = await _http.PatchAsync($"api/clientes/{idCliente}/reactivar", null);
            await ProcesarRespuestaError(response);
        }

        public async Task<ClienteResumenDto?> ObtenerResumenCliente(int idCliente)
        {
            return await _http.GetFromJsonAsync<ClienteResumenDto>($"api/clientes/{idCliente}/resumen");
        }

        public async Task<List<ClienteHistorialCompraDto>> ObtenerHistorialCompras(int idCliente)
        {
            var compras = await _http.GetFromJsonAsync<List<ClienteHistorialCompraDto>>($"api/clientes/{idCliente}/compras");
            return compras ?? new List<ClienteHistorialCompraDto>();
        }

        public async Task<List<ClienteHistorialPagoDto>> ObtenerHistorialPagos(int idCliente)
        {
            var pagos = await _http.GetFromJsonAsync<List<ClienteHistorialPagoDto>>($"api/clientes/{idCliente}/pagos");
            return pagos ?? new List<ClienteHistorialPagoDto>();
        }

        public async Task<List<ClienteHistorialPedidoDto>> ObtenerHistorialPedidos(int idCliente)
        {
            var pedidos = await _http.GetFromJsonAsync<List<ClienteHistorialPedidoDto>>($"api/clientes/{idCliente}/pedidos");
            return pedidos ?? new List<ClienteHistorialPedidoDto>();
        }

        public async Task RegistrarPagoCliente(RegistrarPagoClienteDto pago)
        {
            var response = await _http.PostAsJsonAsync($"api/clientes/{pago.IdCliente}/pagos", pago);
            await ProcesarRespuestaError(response);
        }

        public async Task<ClienteNotasDto?> ObtenerNotas(int idCliente)
        {
            return await _http.GetFromJsonAsync<ClienteNotasDto>($"api/clientes/{idCliente}/notas");
        }

        public async Task ActualizarNotas(int idCliente, string? notas)
        {
            var dto = new ClienteNotasDto { IdCliente = idCliente, Notas = notas };
            var response = await _http.PutAsJsonAsync($"api/clientes/{idCliente}/notas", dto);

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new Exception("Solo la Dueña puede modificar las notas del cliente.");
            }

            await ProcesarRespuestaError(response);
        }


        private async Task ProcesarRespuestaError(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();

                try
                {
                    using var doc = JsonDocument.Parse(content);
                    if (doc.RootElement.TryGetProperty("mensaje", out var mensajeProp))
                    {
                        throw new Exception(mensajeProp.GetString());
                    }
                }
                catch (JsonException)
                {
                }

                throw new Exception(!string.IsNullOrWhiteSpace(content) ? content : "Ocurrió un error inesperado al procesar la solicitud.");
            }
        }
    }
}
