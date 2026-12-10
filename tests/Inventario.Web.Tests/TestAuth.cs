using System.Security.Claims;
using Bunit;
using Inventario.Web.Models;
using Inventario.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Inventario.Web.Tests;

internal static class TestAuth
{
    public static ClaimsPrincipal Crear(string rol = "AdministradorClinico", string usuario = "admin")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "1"),
            new(ClaimTypes.Name, usuario),
            new(ClaimTypes.Role, rol)
        };

        claims.AddRange(PermisosPorRol(rol).Select(x => new Claim("permiso", x)));

        var identity = new ClaimsIdentity(claims, "Pruebas");
        return new ClaimsPrincipal(identity);
    }

    public static ClaimsPrincipal CrearAnonimo() =>
        new(new ClaimsIdentity());

    private static IEnumerable<string> PermisosPorRol(string rol) => rol switch
    {
        "AdministradorClinico" => PermisosWeb.TodosLosCodigos,
        "JefeBodega" =>
        [
            PermisosWeb.OperacionInventario,
            PermisosWeb.GestionBodega,
            PermisosWeb.ReportesFinancieros,
            PermisosWeb.ProveedoresAdministrar,
            PermisosWeb.ReposicionAdministrar,
            PermisosWeb.OrdenesCompraAdministrar,
            PermisosWeb.InventarioAdministrar
        ],
        "CajeroFarmacia" => [PermisosWeb.OperacionInventario],
        _ => []
    };

    public static void Configurar(BunitContext context, ClaimsPrincipal usuario)
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddAuthorizationCore(options =>
        {
            foreach (var codigo in PermisosWeb.TodosLosCodigos)
            {
                options.AddPolicy(codigo, policy => policy.RequireClaim("permiso", codigo));
            }
        });
        context.Services.AddSingleton<IAuthorizationService, TestAuthorizationService>();
        context.Services.AddCascadingAuthenticationState();
        context.Services.AddScoped<AuthenticationStateProvider>(
            _ => new FakeAuthenticationStateProvider(usuario));
        RegistrarApariencia(context);
    }

    public static void RegistrarApariencia(BunitContext context)
    {
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton<IAparienciaService, AparienciaFalsa>();
    }

    private sealed class AparienciaFalsa : IAparienciaService
    {
        public AparienciaDto Actual { get; private set; } = AparienciaDto.PorDefecto();

        public Task CargarAsync() => Task.CompletedTask;

        public void Aplicar(AparienciaDto configuracion) => Actual = configuracion;
    }

    private sealed class FakeAuthenticationStateProvider(ClaimsPrincipal usuario) : AuthenticationStateProvider
    {
        private readonly AuthenticationState _estado = new(usuario);

        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(_estado);
    }

    /// <summary>
    /// Evalúa las políticas basadas en roles y permisos que usan las páginas,
    /// sin depender del modelo de autorización propio de bUnit.
    /// </summary>
    private sealed class TestAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(Evaluar(user, requirements));

        public Task<AuthorizationResult> AuthorizeAsync(
            ClaimsPrincipal user,
            object? resource,
            string policyName) =>
            Task.FromResult(user.Identity?.IsAuthenticated == true
                ? AuthorizationResult.Success()
                : AuthorizationResult.Failed());

        private static AuthorizationResult Evaluar(
            ClaimsPrincipal user,
            IEnumerable<IAuthorizationRequirement> requirements)
        {
            foreach (var requirement in requirements)
            {
                var cumple = requirement switch
                {
                    RolesAuthorizationRequirement roles => roles.AllowedRoles.Any(user.IsInRole),
                    ClaimsAuthorizationRequirement claim =>
                        claim.AllowedValues?.Any(valor => user.HasClaim(claim.ClaimType, valor)) == true,
                    DenyAnonymousAuthorizationRequirement => user.Identity?.IsAuthenticated == true,
                    _ => true
                };

                if (!cumple)
                {
                    return AuthorizationResult.Failed();
                }
            }

            return AuthorizationResult.Success();
        }
    }
}
