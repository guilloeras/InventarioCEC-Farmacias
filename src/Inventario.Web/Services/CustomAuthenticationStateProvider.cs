using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Inventario.Web.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Inventario.Web.Services;

/// <summary>
/// Estado de autenticación respaldado por la cookie del frontend. El framework
/// inyecta el <see cref="ClaimsPrincipal"/> de la cookie tanto en el render
/// estático como al crear el circuito interactivo; aquí solo se valida que la
/// sesión siga existiendo en <see cref="SessionStore"/> y se resuelven los
/// tokens para llamar a la API.
/// </summary>
public class CustomAuthenticationStateProvider(
    IHttpClientFactory httpClientFactory,
    SessionStore sessionStore) : ServerAuthenticationStateProvider
{
    public const string SessionClaim = "inventario:session";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly AuthenticationState Anonymous =
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var state = await base.GetAuthenticationStateAsync();
        if (state.User.Identity?.IsAuthenticated != true)
        {
            return Anonymous;
        }

        var sessionId = state.User.FindFirstValue(SessionClaim);
        return sessionStore.TryGet(sessionId, out _) ? state : Anonymous;
    }

    public UsuarioSesion? GetSesion()
    {
        var state = base.GetAuthenticationStateAsync().GetAwaiter().GetResult();
        if (state.User.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var sessionId = state.User.FindFirstValue(SessionClaim);
        return sessionStore.TryGet(sessionId, out var sesion) ? sesion : null;
    }

    public async Task<bool> RefreshAsync()
    {
        var state = base.GetAuthenticationStateAsync().GetAwaiter().GetResult();
        var sessionId = state.User.FindFirstValue(SessionClaim);
        if (string.IsNullOrWhiteSpace(sessionId)
            || !sessionStore.TryGet(sessionId, out var sesion)
            || string.IsNullOrWhiteSpace(sesion.RefreshToken))
        {
            return false;
        }

        try
        {
            var client = httpClientFactory.CreateClient("Api");
            var response = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest
            {
                RefreshToken = sesion.RefreshToken
            });

            if (!response.IsSuccessStatusCode)
            {
                sessionStore.Eliminar(sessionId);
                NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
                return false;
            }

            var content = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
            if (content is null)
            {
                sessionStore.Eliminar(sessionId);
                NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
                return false;
            }

            sessionStore.Actualizar(sessionId, ToSesion(content));
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static UsuarioSesion ToSesion(LoginResponse response) => new()
    {
        AccessToken = response.AccessToken,
        RefreshToken = response.RefreshToken,
        UsuarioId = response.UsuarioId,
        NombreUsuario = response.NombreUsuario,
        NombreCompleto = response.NombreCompleto,
        Rol = response.Rol,
        Perfiles = response.Perfiles ?? [response.Rol],
        Permisos = response.Permisos ?? [],
        ExpiraEn = response.ExpiraEn,
        RefreshTokenExpiraEn = response.RefreshTokenExpiraEn
    };
}
