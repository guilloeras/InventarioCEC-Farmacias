namespace Inventario.Api.Common.Exceptions;

public sealed class ConflictoInventarioException(string message) : InventarioException(message);
