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
// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

builder.Services.AddScoped<SqlConnectionFactory>();

// Registro de Repositorios (Servidor / API)
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IProductoRepository, ProductoRepository>();
builder.Services.AddScoped<ICompraRepository, CompraRepository>();
builder.Services.AddScoped<IProveedorRepository, ProveedorRepository>();
builder.Services.AddScoped<IVentaRepository, VentaRepository>();
builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
builder.Services.AddScoped<IPanelControlRepository, PanelControlRepository>();
builder.Services.AddScoped<IEstadisticasRepository, EstadisticasRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

// ============================================================
// LOGIN: autenticación (JWT) y autorización
// ============================================================

// Los valores se leen de appsettings (sección "Jwt"). Cada entorno tiene su propia clave.
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

// Si falta la clave o sigue siendo la de ejemplo, la aplicación no arranca y avisa por qué.
// HMAC-SHA256 necesita una clave de al menos 32 caracteres (256 bits).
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
            // Qué revisa el servidor en CADA petición que trae un token:
            ValidateIssuer = true,                 // quién lo emitió
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,               // para quién fue emitido
            ValidAudience = jwtAudience,
            ValidateLifetime = true,               // que no esté vencido
            ValidateIssuerSigningKey = true,       // que la firma sea auténtica (no alterado)
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            // Margen de tolerancia por diferencias de reloj (por defecto serían 5 minutos).
            ClockSkew = TimeSpan.FromSeconds(30),

            // Qué claims se usan como "rol" y como "nombre" del usuario autenticado.
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    });

builder.Services.AddAuthorization();

// Servicio que crea los tokens y utilidad de Identity para cifrar y verificar contraseñas.
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

// ============================================================

// NOTA: antes acá se registraban un HttpClient y los servicios del Client (ClienteService, VentaService, etc.)
// para el prerenderizado en el servidor. Ya no hacen falta: todas las pantallas corren en el navegador
// (WebAssembly sin prerenderizado) y esos servicios se registran en el Program.cs del Client.

var app = builder.Build();

// Configure the HTTP request pipeline.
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

// El orden importa: primero se identifica a la persona (Authentication)
// y recién después se decide qué puede hacer (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(LIBRERIA_M.Client._Imports).Assembly);

// Agregado para resolver el enrutamiento en servidores remotos como IIS
app.MapFallbackToFile("index.html");

app.Run();
