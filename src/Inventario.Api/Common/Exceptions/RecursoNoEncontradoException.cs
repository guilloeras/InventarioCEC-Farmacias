namespace Inventario.Api.Common.Exceptions;

public sealed class RecursoNoEncontradoException(string message) : InventarioException(message);
