using System.Net.Http.Json;
using System.Text.Json;
using LIBRERIA_M.Client.Models.Stock;

namespace LIBRERIA_M.Client.Services;

public class ProductoService
{
    private readonly HttpClient _http;

    public ProductoService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<ProductoDto>> ObtenerProductos()
    {
        var productos =
            await _http.GetFromJsonAsync<List<ProductoDto>>
            ("api/producto");

        return productos ?? new List<ProductoDto>();
    }

    public async Task<ProductoDto?> ObtenerProductoPorId(int id)
    {
        return await _http.GetFromJsonAsync<ProductoDto>(
            $"api/producto/{id}");
    }

    public async Task CrearProducto(ProductoDto producto)
    {
        var response = await _http.PostAsJsonAsync(
            "api/producto",
            producto);

        await ProcesarRespuestaError(response);
    }

    public async Task ActualizarProducto(ProductoDto producto)
    {
        var response = await _http.PutAsJsonAsync(
            "api/producto",
            producto);

        await ProcesarRespuestaError(response);
    }

    public async Task<ProductoGuardadoResultadoDto> GuardarProductoConCompra(GuardarProductoConCompraDto dto)
    {
        var response = await _http.PostAsJsonAsync(
            "api/producto/guardar-con-compra",
            dto);

        await ProcesarRespuestaError(response);

        var resultado = await response.Content.ReadFromJsonAsync<ProductoGuardadoResultadoDto>();

        return resultado ?? new ProductoGuardadoResultadoDto();
    }

    public async Task DesactivarProducto(int idProducto)
    {
        await _http.DeleteAsync(
            $"api/producto/{idProducto}");
    }

    public async Task ReactivarProducto(int idProducto)
    {
        await _http.PutAsync(
            $"api/producto/reactivar/{idProducto}",
            null);
    }

    private static async Task ProcesarRespuestaError(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var content = await response.Content.ReadAsStringAsync();

        try
        {
            using var doc = JsonDocument.Parse(content);

            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("mensaje", out var mensajeProp)
                    && mensajeProp.ValueKind == JsonValueKind.String
                    && !string.IsNullOrWhiteSpace(mensajeProp.GetString()))
                {
                    throw new Exception(mensajeProp.GetString());
                }

                if (doc.RootElement.TryGetProperty("errors", out var erroresProp)
                    && erroresProp.ValueKind == JsonValueKind.Object)
                {
                    foreach (var campo in erroresProp.EnumerateObject())
                    {
                        if (campo.Value.ValueKind != JsonValueKind.Array)
                            continue;

                        foreach (var error in campo.Value.EnumerateArray())
                        {
                            var texto = error.GetString();

                            if (!string.IsNullOrWhiteSpace(texto))
                                throw new Exception(texto);
                        }
                    }
                }
            }
        }
        catch (JsonException)
        {
        }

        if (response.StatusCode == System.Net.HttpStatusCode.Forbidden)
            throw new Exception("No tiene permiso para realizar esta acción.");

        throw new Exception(!string.IsNullOrWhiteSpace(content)
            ? content
            : "Ocurrió un error inesperado al procesar la solicitud.");
    }
}
