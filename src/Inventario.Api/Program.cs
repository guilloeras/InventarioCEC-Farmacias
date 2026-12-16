using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Inventario.Api.Common.Exceptions;
using Inventario.Api.Data;
using Inventario.Api.Domain;
using Inventario.Api.Security;
using Inventario.Api.Services;
using Inventario.Api.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContextPool<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString, sql =>
    {
        sql.CommandTimeout(60);
        sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
        sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
    });

    if (builder.Environment.IsDevelopment())
    {
        options.EnableDetailedErrors();
        options.EnableSensitiveDataLogging();
    }
}, poolSize: 128);

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(x => !string.IsNullOrWhiteSpace(x.Issuer), "Jwt:Issuer es obligatorio.")
    .Validate(x => !string.IsNullOrWhiteSpace(x.Audience), "Jwt:Audience es obligatorio.")
    .Validate(x => x.Secret.Length >= 32, "Jwt:Secret debe tener al menos 32 caracteres.")
    .Validate(x => x.ExpirationMinutes is > 0 and <= 1440, "Jwt:ExpirationMinutes debe estar entre 1 y 1440.")
    .Validate(x => x.RefreshTokenDays is > 0 and <= 90, "Jwt:RefreshTokenDays debe estar entre 1 y 90.")
    .ValidateOnStart();

builder.Services.AddOptions<SeedOptions>()
    .Bind(builder.Configuration.GetSection(SeedOptions.SectionName));

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta la sección de configuración 'Jwt'.");

if (string.IsNullOrWhiteSpace(jwt.Issuer)
    || string.IsNullOrWhiteSpace(jwt.Audience)
    || jwt.Secret.Length < 32
    || jwt.ExpirationMinutes is <= 0 or > 1440
    || jwt.RefreshTokenDays is <= 0 or > 90)
{
    throw new InvalidOperationException(
        "La configuración JWT es inválida. Defina Jwt:Issuer, Jwt:Audience, Jwt:Secret (mínimo 32 caracteres), Jwt:ExpirationMinutes y Jwt:RefreshTokenDays.");
}

if (!builder.Environment.IsDevelopment()
    && !builder.Environment.IsEnvironment("Testing")
    && jwt.Secret.Contains("DEV-ONLY", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "No se puede usar el secreto JWT de desarrollo en producción. Configure Jwt:Secret mediante la variable de entorno Jwt__Secret.");
}

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.SaveToken = false;
        options.MapInboundClaims = true;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.Zero,
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                logger.LogWarning(
                    context.Exception,
                    "Token JWT rechazado para {Method} {Path}.",
                    context.Request.Method,
                    context.Request.Path);
                return Task.CompletedTask;
            }
        };
    });

var autorizacion = builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

foreach (var codigo in PermisosSistema.TodosLosCodigos)
{
    autorizacion.AddPolicy(codigo, policy => policy.RequireClaim("permiso", codigo));
}

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (allowedOrigins.Length == 0)
        {
            policy.SetIsOriginAllowed(_ => false);
            return;
        }

        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var limiteLogin = builder.Environment.IsEnvironment("Testing") ? 10_000 : 5;
var limiteTokens = builder.Environment.IsEnvironment("Testing") ? 10_000 : 20;

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limiteLogin,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("token", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocido",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limiteTokens,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Instance = context.HttpContext.Request.Path;
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddOpenApi();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IInventarioService, InventarioService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<IArticuloService, ArticuloService>();
builder.Services.AddScoped<ISucursalService, SucursalService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IPerfilService, PerfilService>();
builder.Services.AddScoped<IPrecioService, PrecioService>();
builder.Services.AddScoped<IConfiguracionPrecioService, ConfiguracionPrecioService>();
builder.Services.AddScoped<IAparienciaService, AparienciaService>();
builder.Services.AddScoped<IIntegracionConsumoService, IntegracionConsumoService>();
builder.Services.AddScoped<IMapeoArticuloExternoService, MapeoArticuloExternoService>();
builder.Services.AddScoped<IConvenioService, ConvenioService>();
builder.Services.AddScoped<IEntradaCompraService, EntradaCompraService>();
builder.Services.AddScoped<IProveedorService, ProveedorService>();
builder.Services.AddScoped<IArticuloProveedorService, ArticuloProveedorService>();
builder.Services.AddScoped<IConfiguracionReposicionService, ConfiguracionReposicionService>();
builder.Services.AddScoped<IReposicionService, ReposicionService>();
builder.Services.AddScoped<IOrdenCompraService, OrdenCompraService>();
builder.Services.AddScoped<DatabaseInitializer>();
builder.Services.AddHostedService<StockMonitorWorker>();
builder.Services.AddHostedService<RefreshTokenCleanupWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    app.MapScalarApiReference("/swagger", options =>
    {
        options.WithTitle("Inventario API")
               .WithClassicLayout()
               .ExpandAllTags()
               .SortTagsAlphabetically();
    }).AllowAnonymous();
}

app.MapGet("/health", (TimeProvider timeProvider) => Results.Ok(new
{
    status = "ok",
    timestamp = timeProvider.GetUtcNow()
}))
.AllowAnonymous();

await using (var scope = app.Services.CreateAsyncScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(app.Lifetime.ApplicationStopping);
}

await app.RunAsync();

public partial class Program;


