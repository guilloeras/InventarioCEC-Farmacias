using System.Collections.Concurrent;
using Inventario.Web.Models;

namespace Inventario.Web.Services;

/// <summary>
/// Almacén en memoria de las sesiones activas del frontend. El identificador
/// de sesión viaja en la cookie de autenticación y los tokens JWT se guardan
/// aquí, de modo que una recarga completa de la página conserva la sesión sin
/// exponer los tokens en el navegador.
/// </summary>
public sealed class SessionStore
{
    private readonly ConcurrentDictionary<string, UsuarioSesion> _sesiones =
        new(StringComparer.Ordinal);

    public string Crear(UsuarioSesion sesion)
    {
        var id = Guid.NewGuid().ToString("N");
        _sesiones[id] = sesion;
        return id;
    }

    public bool TryGet(string? id, out UsuarioSesion sesion)
    {
        if (!string.IsNullOrWhiteSpace(id)
            && _sesiones.TryGetValue(id, out var encontrada))
        {
            sesion = encontrada;
            return true;
        }

        sesion = null!;
        return false;
    }

    public void Actualizar(string id, UsuarioSesion sesion) => _sesiones[id] = sesion;

    public void Eliminar(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            _sesiones.TryRemove(id, out _);
        }
    }
}
