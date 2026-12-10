namespace Inventario.Api.Common.Exceptions;

public sealed class StockInsuficienteException(string message) : InventarioException(message);
