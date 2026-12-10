using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Api.Common.Exceptions;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            DomainValidationException ex => (StatusCodes.Status400BadRequest, "Solicitud inválida", ex.Message),
            RecursoNoEncontradoException ex => (StatusCodes.Status404NotFound, "Recurso no encontrado", ex.Message),
            StockInsuficienteException ex => (StatusCodes.Status409Conflict, "Stock insuficiente", ex.Message),
            ConflictoInventarioException ex => (StatusCodes.Status409Conflict, "Conflicto de inventario", ex.Message),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "Conflicto de concurrencia",
                "El inventario fue modificado por otra transacción. Reintente la operación."),
            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "Conflicto de datos",
                "No fue posible guardar los cambios debido a una restricción de la base de datos."),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "No autorizado",
                "El token no contiene un usuario válido."),
            OperationCanceledException when httpContext.RequestAborted.IsCancellationRequested => (
                StatusCodes.Status499ClientClosedRequest,
                "Solicitud cancelada",
                "La solicitud fue cancelada por el cliente."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Error interno del servidor",
                "Se produjo un error no controlado al procesar la solicitud.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(exception, "Solicitud rechazada con estado {StatusCode} en {Method} {Path}", statusCode, httpContext.Request.Method, httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions = { ["traceId"] = httpContext.TraceIdentifier }
        };

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
