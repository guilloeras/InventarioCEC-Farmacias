using Inventario.Api.Domain.Entities;

namespace Inventario.Api.Security;

public sealed record TokenGenerado(string AccessToken, DateTimeOffset ExpiraEn, int ExpiraEnSegundos);

public interface ITokenService
{
    TokenGenerado Generar(Usuario usuario);

    TokenGenerado Generar(
        Usuario usuario,
        IReadOnlyList<string> perfiles,
        IReadOnlyList<string> permisos);
}
