using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Inventario.Web.Models;

namespace Inventario.Web.Services;

public class ApiException(string message, HttpStatusCode statusCode) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

/// <summary>
/// Cliente HTTP autenticado contra la API. Adjunta el access token y,
/// ante un 401, intenta refrescar la sesión una sola vez.
/// </summary>
public class ApiClient(IHttpClientFactory httpClientFactory, CustomAuthenticationStateProvider authProvider) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<T?> GetAsync<T>(string path) =>
        SendAsync<T>(() => new HttpRequestMessage(HttpMethod.Get, path));

    public Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body) =>
        SendAsync<TResponse>(() => new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        });

    public Task<TResponse?> PostAsync<TResponse>(string path, HttpContent content) =>
        SendAsync<TResponse>(() => new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = content
        });

    public Task<TResponse?> PutAsync<TRequest, TResponse>(string path, TRequest body) =>
        SendAsync<TResponse>(() => new HttpRequestMessage(HttpMethod.Put, path)
        {
            Content = JsonContent.Create(body)
        });

    public Task PostAsync<TRequest>(string path, TRequest body) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        });

    public Task DeleteAsync(string path) =>
        SendAsync(() => new HttpRequestMessage(HttpMethod.Delete, path));

    public async Task<DownloadedFile> DownloadAsync(string path)
    {
        var response = await SendWithAuthAsync(() => new HttpRequestMessage(HttpMethod.Get, path));
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var refreshed = await authProvider.RefreshAsync();
            response.Dispose();
            if (!refreshed)
                throw new ApiException("La sesión expiró. Vuelva a iniciar sesión.", HttpStatusCode.Unauthorized);
            response = await SendWithAuthAsync(() => new HttpRequestMessage(HttpMethod.Get, path));
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw await CreateExceptionAsync(response);

            var bytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = GetFileName(response) ?? "exportacion";
            return new DownloadedFile(bytes, contentType, fileName);
        }
    }

    private static string? GetFileName(HttpResponseMessage response)
    {
        var cd = response.Content.Headers.ContentDisposition;
        if (!string.IsNullOrWhiteSpace(cd?.FileNameStar)) return cd.FileNameStar.Trim('"');
        if (!string.IsNullOrWhiteSpace(cd?.FileName)) return cd.FileName.Trim('"');
        return null;
    }

    private async Task<T?> SendAsync<T>(Func<HttpRequestMessage> requestFactory)
    {
        var response = await SendWithAuthAsync(requestFactory);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var refreshed = await authProvider.RefreshAsync();
            response.Dispose();

            if (!refreshed)
                throw new ApiException("La sesión expiró. Vuelva a iniciar sesión.", HttpStatusCode.Unauthorized);

            response = await SendWithAuthAsync(requestFactory);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw await CreateExceptionAsync(response);

            if (response.StatusCode == HttpStatusCode.NoContent)
                return default;

            return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        }
    }

    private async Task SendAsync(Func<HttpRequestMessage> requestFactory)
    {
        var response = await SendWithAuthAsync(requestFactory);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var refreshed = await authProvider.RefreshAsync();
            response.Dispose();

            if (!refreshed)
                throw new ApiException("La sesión expiró. Vuelva a iniciar sesión.", HttpStatusCode.Unauthorized);

            response = await SendWithAuthAsync(requestFactory);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw await CreateExceptionAsync(response);
        }
    }

    private async Task<HttpResponseMessage> SendWithAuthAsync(Func<HttpRequestMessage> requestFactory)
    {
        var sesion = authProvider.GetSesion();
        if (sesion is null)
            throw new ApiException("No hay una sesión activa.", HttpStatusCode.Unauthorized);

        var client = httpClientFactory.CreateClient("Api");
        var request = requestFactory();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", sesion.AccessToken);

        return await client.SendAsync(request);
    }

    private static async Task<ApiException> CreateExceptionAsync(HttpResponseMessage response)
    {
        var mensaje = $"Error {(int)response.StatusCode} al comunicarse con la API.";

        try
        {
            var json = await response.Content.ReadAsStringAsync();
            if (!string.IsNullOrWhiteSpace(json))
            {
                using var document = JsonDocument.Parse(json);
                var root = document.RootElement;

                if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                {
                    mensaje = detail.GetString()!;
                }
                else if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                {
                    mensaje = title.GetString()!;
                }

                if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    var mensajes = errors.EnumerateObject()
                        .SelectMany(p => p.Value.ValueKind == JsonValueKind.Array
                            ? p.Value.EnumerateArray().Select(v => v.GetString())
                            : [p.Value.GetString()])
                        .Where(m => !string.IsNullOrWhiteSpace(m));

                    var detalle = string.Join(" ", mensajes);
                    if (!string.IsNullOrWhiteSpace(detalle))
                        mensaje = detalle;
                }
            }
        }
        catch (JsonException)
        {
            // Se conserva el mensaje genérico.
        }

        return new ApiException(mensaje, response.StatusCode);
    }
}

