namespace Inventario.Web.Models;

/// <summary>Elemento de una barra horizontal del dashboard.</summary>
public sealed class DashboardBarItem
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
    public double? Marker { get; set; }
    public string DisplayValue { get; set; } = string.Empty;
    public string Tone { get; set; } = "accent";
}

/// <summary>Segmento de un gráfico de dona del dashboard.</summary>
public sealed class DashboardDonutSegment
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
    public string DisplayValue { get; set; } = string.Empty;
    public string Color { get; set; } = "#2563eb";
}

/// <summary>Columna de un gráfico vertical del dashboard.</summary>
public sealed class DashboardColumnItem
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
    public string DisplayValue { get; set; } = string.Empty;
    public string Tone { get; set; } = "accent";
}
