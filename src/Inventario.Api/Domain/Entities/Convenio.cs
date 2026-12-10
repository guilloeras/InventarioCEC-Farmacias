namespace Inventario.Api.Domain.Entities;

public sealed class Convenio
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Aseguradora { get; set; } = string.Empty;
    public decimal PorcentajeCoaseguro { get; set; }
    public decimal CopagoFijo { get; set; }
    public DateOnly VigenteDesde { get; set; }
    public DateOnly? VigenteHasta { get; set; }
    public bool Activo { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];

    public ICollection<TarifarioPrecio> Tarifarios { get; set; } = [];
}
