namespace Inventario.Api.Common.Exceptions;

public sealed class DomainValidationException(string message) : InventarioException(message);
