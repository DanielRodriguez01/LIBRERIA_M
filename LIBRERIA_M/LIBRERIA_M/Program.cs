using LIBRERIA_M.Components;
using LIBRERIA_M.Data;
using LIBRERIA_M.Models.Auth;
using LIBRERIA_M.Repositories.Cliente;
using LIBRERIA_M.Repositories.Compra;
using LIBRERIA_M.Repositories.Estadisticas;
using LIBRERIA_M.Repositories.Panel_de_Control;
using LIBRERIA_M.Repositories.Pedido;
using LIBRERIA_M.Repositories.Producto;
using LIBRERIA_M.Repositories.Proveedor;
using LIBRERIA_M.Repositories.Usuarios;
using LIBRERIA_M.Repositories.Ventas;
using LIBRERIA_M.Seguridad;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddScoped<SqlConnectionFactory>();

builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IProductoRepository, ProductoRepository>();
builder.Services.AddScoped<ICompraRepository, CompraRepository>();
builder.Services.AddScoped<IProveedorRepository, ProveedorRepository>();
builder.Services.AddScoped<IVentaRepository, VentaRepository>();
builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
builder.Services.AddScoped<IPanelControlRepository, PanelControlRepository>();
builder.Services.AddScoped<IEstadisticasRepository, EstadisticasRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();


var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];


if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32 || jwtKey.StartsWith("REEMPLAZAR"))
{
    throw new InvalidOperationException(
        "Falta configurar Jwt:Key en appsettings. Debe ser una clave aleatoria de al menos 32 caracteres.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "Falta configurar Jwt:Issuer y Jwt:Audience en appsettings.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,                 
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,               
            ValidAudience = jwtAudience,
            ValidateLifetime = true,               
            ValidateIssuerSigningKey = true,       
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            ClockSkew = TimeSpan.FromSeconds(30),

            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();



var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection();


app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(LIBRERIA_M.Client._Imports).Assembly);

app.MapFallbackToFile("index.html");

app.Run();
