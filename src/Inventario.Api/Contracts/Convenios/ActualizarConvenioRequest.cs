using System.ComponentModel.DataAnnotations;

namespace Inventario.Api.Contracts.Convenios;

public sealed class ActualizarConvenioRequest
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    public string Codigo { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Nombre { get; init; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Aseguradora { get; init; } = string.Empty;

    [Range(typeof(decimal), "0", "100")]
    public decimal PorcentajeCoaseguro { get; init; }

    [Range(typeof(decimal), "0", "999.99")]
    public decimal CopagoFijo { get; init; }

    public DateOnly VigenteDesde { get; init; }
    public DateOnly? VigenteHasta { get; init; }
    public bool Activo { get; init; } = true;
}
