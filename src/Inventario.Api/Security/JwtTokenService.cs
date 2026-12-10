using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Inventario.Api.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Inventario.Api.Security;

public sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public TokenGenerado Generar(Usuario usuario) => Generar(usuario, [usuario.Rol], []);

    public TokenGenerado Generar(
        Usuario usuario,
        IReadOnlyList<string> perfiles,
        IReadOnlyList<string> permisos)
    {
        var emitidoEn = timeProvider.GetUtcNow();
        var expiraEn = emitidoEn.AddMinutes(_options.ExpirationMinutes);
        var usuarioId = usuario.Id.ToString(CultureInfo.InvariantCulture);

        var codigosPerfiles = perfiles.Count > 0 ? perfiles.ToList() : [usuario.Rol];
        if (!codigosPerfiles.Contains(usuario.Rol, StringComparer.Ordinal))
        {
            codigosPerfiles.Insert(0, usuario.Rol);
        }

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId),
            new(ClaimTypes.NameIdentifier, usuarioId),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("nombreCompleto", usuario.NombreCompleto)
        };

        claims.AddRange(codigosPerfiles.Select(x => new Claim(ClaimTypes.Role, x)));
        claims.AddRange(codigosPerfiles.Select(x => new Claim("perfil", x)));
        claims.AddRange(permisos.Select(x => new Claim("permiso", x)));

        if (usuario.SucursalId is int sucursalId)
        {
            claims.Add(new Claim("sucursalId", sucursalId.ToString(CultureInfo.InvariantCulture)));
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: emitidoEn.UtcDateTime,
            expires: expiraEn.UtcDateTime,
            signingCredentials: credentials);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var segundos = (int)Math.Ceiling((expiraEn - emitidoEn).TotalSeconds);

        return new TokenGenerado(accessToken, expiraEn, segundos);
    }
}
