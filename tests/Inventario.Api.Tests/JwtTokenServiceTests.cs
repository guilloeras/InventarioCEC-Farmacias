using System.IdentityModel.Tokens.Jwt;
using Inventario.Api.Domain;
using Inventario.Api.Domain.Entities;
using Inventario.Api.Security;
using Microsoft.Extensions.Options;

namespace Inventario.Api.Tests;

public sealed class JwtTokenServiceTests
{
    private static readonly JwtOptions Options = new()
    {
        Issuer = "Inventario.Test",
        Audience = "Inventario.Test.Clientes",
        Secret = "TEST-ONLY-JWT-Key-2026-0123456789abcdef-0123456789",
        ExpirationMinutes = 30,
        RefreshTokenDays = 7
    };

    [Fact]
    public void Generar_IncluyeClaimsYExpiracion()
    {
        var service = new JwtTokenService(
            Microsoft.Extensions.Options.Options.Create(Options),
            TimeProvider.System);

        var usuario = new Usuario
        {
            Id = 42,
            NombreUsuario = "admin",
            NombreCompleto = "Administrador de Pruebas",
            Rol = RolesSistema.AdministradorClinico,
            SucursalId = 7,
            Activo = true
        };

        var generado = service.Generar(usuario);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(generado.AccessToken);

        Assert.Equal(Options.Issuer, jwt.Issuer);
        Assert.Contains(jwt.Audiences, x => x == Options.Audience);
        Assert.Contains(jwt.Claims, x => x.Type == JwtRegisteredClaimNames.Sub && x.Value == "42");
        Assert.Contains(jwt.Claims, x => x.Type == "sucursalId" && x.Value == "7");
        Assert.Contains(jwt.Claims, x => x.Value == RolesSistema.AdministradorClinico);
        Assert.True(generado.ExpiraEn <= DateTimeOffset.UtcNow.AddMinutes(31));
        Assert.True(generado.ExpiraEnSegundos is > 0 and <= 1800);
    }

    [Fact]
    public void Generar_SinSucursal_NoIncluyeClaimSucursal()
    {
        var service = new JwtTokenService(
            Microsoft.Extensions.Options.Options.Create(Options),
            TimeProvider.System);

        var usuario = new Usuario
        {
            Id = 7,
            NombreUsuario = "cajero",
            NombreCompleto = "Cajero de Pruebas",
            Rol = RolesSistema.CajeroFarmacia,
            Activo = true
        };

        var generado = service.Generar(usuario);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(generado.AccessToken);

        Assert.DoesNotContain(jwt.Claims, x => x.Type == "sucursalId");
    }
}
