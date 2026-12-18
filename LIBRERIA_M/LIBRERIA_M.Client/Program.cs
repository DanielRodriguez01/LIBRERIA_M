using LIBRERIA_M.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddScoped<AuthService>();

builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());


builder.Services.AddScoped(sp =>
{
    var manejador = new AuthorizationMessageHandler(
        sp.GetRequiredService<AuthService>(),
        sp.GetRequiredService<NavigationManager>())
    {
        InnerHandler = new HttpClientHandler()
    };

    return new HttpClient(manejador)
    {
        BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
    };
});

builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<ProductoService>();
builder.Services.AddScoped<CompraService>();
builder.Services.AddScoped<ProveedorService>();
builder.Services.AddScoped<VentaService>();
builder.Services.AddScoped<PedidoService>();
builder.Services.AddScoped<PanelControlService>();
builder.Services.AddScoped<EstadisticasService>();
builder.Services.AddScoped<UsuarioService>();


await builder.Build().RunAsync();
