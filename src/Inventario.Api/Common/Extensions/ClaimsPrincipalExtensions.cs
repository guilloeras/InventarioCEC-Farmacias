using System.Globalization;
using System.Security.Claims;

namespace Inventario.Api.Common.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUsuarioId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var usuarioId) || usuarioId <= 0)
        {
            throw new UnauthorizedAccessException("El token no contiene un identificador de usuario válido.");
        }

        return usuarioId;
    }

    public static int? GetSucursalId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("sucursalId");

        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sucursalId)
            ? sucursalId
            : null;
    }
}
