using System.Net.Http;

namespace Inventario.Web.Services;

public sealed record DownloadedFile(byte[] Content, string ContentType, string FileName);

/// <summary>
/// Contrato del cliente HTTP usado por las páginas para comunicarse con la API.
/// Permite sustituirlo en pruebas sin depender de un servidor real.
/// </summary>
public interface IApiClient
{
    Task<T?> GetAsync<T>(string path);

    Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body);

    /// <summary>Envía contenido multipart (por ejemplo, la imagen del logo).</summary>
    Task<TResponse?> PostAsync<TResponse>(string path, HttpContent content);

    Task<TResponse?> PutAsync<TRequest, TResponse>(string path, TRequest body);

    Task PostAsync<TRequest>(string path, TRequest body);

    Task DeleteAsync(string path);

    Task<DownloadedFile> DownloadAsync(string path);
}
