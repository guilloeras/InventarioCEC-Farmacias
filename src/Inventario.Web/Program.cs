using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Inventario.Web.Components;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBaseUrl))
{
    if (!builder.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Falta ApiBaseUrl. Configure la variable de entorno ApiBaseUrl con la URL HTTPS de la API.");
    }

    apiBaseUrl = "http://localhost:5283";
}

if (!Uri.TryCreate(apiBaseUrl, UriKind.Absolute, out var apiUri))
{
    throw new InvalidOperationException(
        "ApiBaseUrl debe ser una URL absoluta. Configúrela con la variable de entorno ApiBaseUrl.");
}

if (!builder.Environment.IsDevelopment()
    && !builder.Environment.IsEnvironment("Testing")
    && apiUri.Scheme != Uri.UriSchemeHttps)
{
    throw new InvalidOperationException(
        "En producción ApiBaseUrl debe usar HTTPS. Configure la variable de entorno ApiBaseUrl.");
}

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "Inventario.Web.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
var autorizacion = builder.Services.AddAuthorizationBuilder();
foreach (var codigo in PermisosWeb.TodosLosCodigos)
{
    autorizacion.AddPolicy(codigo, policy => policy.RequireClaim("permiso", codigo));
}
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddScoped(sp => (CustomAuthenticationStateProvider)sp.GetRequiredService<AuthenticationStateProvider>());
builder.Services.AddScoped<ApiClient>();
builder.Services.AddScoped<IApiClient>(sp => sp.GetRequiredService<ApiClient>());
builder.Services.AddScoped<IAparienciaService, AparienciaService>();

builder.Services.AddHttpClient("Api", client =>
{
    client.BaseAddress = apiUri;
    client.Timeout = TimeSpan.FromSeconds(30);
});

var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();

app.MapPost("/auth/login", async (
    LoginRequest request,
    IHttpClientFactory httpClientFactory,
    SessionStore sessionStore,
    HttpContext httpContext) =>
{
    if (string.IsNullOrWhiteSpace(request.NombreUsuario) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest();
    }

    var client = httpClientFactory.CreateClient("Api");
    HttpResponseMessage response;

    try
    {
        response = await client.PostAsJsonAsync("/api/auth/login", request);
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "No se pudo contactar la API de inventario.",
            statusCode: StatusCodes.Status502BadGateway);
    }

    if (!response.IsSuccessStatusCode)
    {
        return Results.Unauthorized();
    }

    var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
    if (login is null)
    {
        return Results.Problem(
            "La API devolvió una respuesta inválida.",
            statusCode: StatusCodes.Status502BadGateway);
    }

    var sesion = new UsuarioSesion
    {
        AccessToken = login.AccessToken,
        RefreshToken = login.RefreshToken,
        UsuarioId = login.UsuarioId,
        NombreUsuario = login.NombreUsuario,
        NombreCompleto = login.NombreCompleto,
        Rol = login.Rol,
        Perfiles = login.Perfiles ?? [login.Rol],
        Permisos = login.Permisos ?? [],
        ExpiraEn = login.ExpiraEn,
        RefreshTokenExpiraEn = login.RefreshTokenExpiraEn
    };

    var sessionId = sessionStore.Crear(sesion);

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, sesion.UsuarioId.ToString()),
        new(ClaimTypes.Name, sesion.NombreUsuario),
        new(ClaimTypes.Role, sesion.Rol),
        new(ClaimTypes.GivenName, sesion.NombreCompleto),
        new(CustomAuthenticationStateProvider.SessionClaim, sessionId)
    };

    claims.AddRange(sesion.Perfiles
        .Where(x => x != sesion.Rol)
        .Select(x => new Claim(ClaimTypes.Role, x)));
    claims.AddRange(sesion.Permisos.Select(x => new Claim("permiso", x)));

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

    await httpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties
        {
            IsPersistent = true,
            ExpiresUtc = sesion.RefreshTokenExpiraEn
        });

    return Results.Ok(new { sesion.NombreUsuario, sesion.NombreCompleto, sesion.Rol });
}).AllowAnonymous();

app.MapPost("/auth/logout", async (
    HttpContext httpContext,
    SessionStore sessionStore) =>
{
    var sessionId = httpContext.User.FindFirstValue(CustomAuthenticationStateProvider.SessionClaim);
    sessionStore.Eliminar(sessionId);
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
}).AllowAnonymous();

// El logo se sirve desde la API, pero se expone bajo el origen del frontend para
// que el navegador lo cargue en login, menú y dashboard sin exponer la URL de la API.
app.MapGet("/api/apariencia/logo", async (
    IHttpClientFactory httpClientFactory,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var client = httpClientFactory.CreateClient("Api");

    try
    {
        using var respuesta = await client.GetAsync(
            $"/api/apariencia/logo{httpContext.Request.QueryString}",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (respuesta.StatusCode == HttpStatusCode.NotFound)
        {
            return Results.NotFound();
        }

        if (!respuesta.IsSuccessStatusCode)
        {
            return Results.StatusCode(StatusCodes.Status502BadGateway);
        }

        var contenido = await respuesta.Content.ReadAsByteArrayAsync(cancellationToken);
        var tipo = respuesta.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        httpContext.Response.Headers.CacheControl = "public, max-age=3600";
        return Results.File(contenido, tipo);
    }
    catch (HttpRequestException)
    {
        return Results.Problem(
            "No se pudo contactar la API de inventario.",
            statusCode: StatusCodes.Status502BadGateway);
    }
}).AllowAnonymous();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
