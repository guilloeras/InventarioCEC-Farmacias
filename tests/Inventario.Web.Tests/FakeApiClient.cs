using System.Net.Http;
using Inventario.Web.Services;

namespace Inventario.Web.Tests;

/// <summary>
/// Cliente de API falso para probar componentes sin un servidor HTTP real.
/// </summary>
internal sealed class FakeApiClient : IApiClient
{
    public List<string> GetRequests { get; } = [];

    public List<(string Path, object? Body)> Writes { get; } = [];

    public Func<string, object?>? GetResolver { get; set; }

    public Func<string, object?, object?>? WriteResolver { get; set; }

    public Func<string, DownloadedFile>? DownloadResolver { get; set; }

    public Task<T?> GetAsync<T>(string path)
    {
        GetRequests.Add(path);
        var value = GetResolver?.Invoke(path);
        return Task.FromResult(value is T typed ? typed : default);
    }

    public Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body)
    {
        Writes.Add((path, body));
        var value = WriteResolver?.Invoke(path, body);
        return Task.FromResult(value is TResponse typed ? typed : default);
    }

    public Task<TResponse?> PostAsync<TResponse>(string path, HttpContent content)
    {
        Writes.Add((path, content));
        var value = WriteResolver?.Invoke(path, content);
        return Task.FromResult(value is TResponse typed ? typed : default);
    }

    public Task<TResponse?> PutAsync<TRequest, TResponse>(string path, TRequest body)
    {
        Writes.Add((path, body));
        var value = WriteResolver?.Invoke(path, body);
        return Task.FromResult(value is TResponse typed ? typed : default);
    }

    public Task PostAsync<TRequest>(string path, TRequest body)
    {
        Writes.Add((path, body));
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string path)
    {
        Writes.Add((path, null));
        WriteResolver?.Invoke(path, null);
        return Task.CompletedTask;
    }

    public Task<DownloadedFile> DownloadAsync(string path)
    {
        GetRequests.Add(path);
        if (DownloadResolver is not null)
            return Task.FromResult(DownloadResolver(path));

        return Task.FromResult(new DownloadedFile([1, 2, 3], "application/octet-stream", "export.bin"));
    }
}
