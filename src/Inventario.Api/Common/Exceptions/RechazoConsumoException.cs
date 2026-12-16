namespace Inventario.Api.Common.Exceptions;

public sealed class RechazoConsumoException(string message) : InventarioException(message);
