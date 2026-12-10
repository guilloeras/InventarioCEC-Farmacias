using Inventario.Api.Contracts.Apariencia;

namespace Inventario.Api.Services;

public interface IAparienciaService
{
    Task<AparienciaDto> ObtenerAsync(CancellationToken cancellationToken);

    Task<AparienciaDto> ActualizarAsync(
        UpsertAparienciaRequest request,
        CancellationToken cancellationToken);

    Task<AparienciaDto> SubirLogoAsync(
        byte[] contenido,
        string nombreArchivo,
        CancellationToken cancellationToken);

    Task<AparienciaDto> EliminarLogoAsync(CancellationToken cancellationToken);

    Task<(byte[] Contenido, string ContentType)?> ObtenerLogoAsync(CancellationToken cancellationToken);
}
