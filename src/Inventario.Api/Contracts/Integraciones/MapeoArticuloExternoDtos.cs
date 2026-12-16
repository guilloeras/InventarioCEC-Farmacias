namespace Inventario.Api.Contracts.Integraciones;

public sealed class MapeoArticuloExternoDto
{
    public int Id { get; set; }
    public int IntegracionSistemaId { get; set; }
    public string Sistema { get; set; } = string.Empty;
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public string ArticuloCodigo { get; set; } = string.Empty;
    public string ArticuloNombre { get; set; } = string.Empty;
    public int? SucursalId { get; set; }
    public string? SucursalCodigo { get; set; }
    public string? SucursalNombre { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class MapeoArticuloExternoForm
{
    public string Sistema { get; set; } = string.Empty;
    public string CodigoExterno { get; set; } = string.Empty;
    public int ArticuloId { get; set; }
    public int? SucursalId { get; set; }
    public bool Activo { get; set; } = true;
}
