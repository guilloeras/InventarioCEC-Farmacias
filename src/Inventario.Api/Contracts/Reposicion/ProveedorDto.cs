namespace Inventario.Api.Contracts.Reposicion;

public sealed class ProveedorDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? RazonSocial { get; set; }
    public string? Contacto { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? Direccion { get; set; }
    public string? Notas { get; set; }
    public int DiasEntrega { get; set; }
    public decimal MinimoCompra { get; set; }
    public bool Activo { get; set; }
    public int Fuentes { get; set; }
}
