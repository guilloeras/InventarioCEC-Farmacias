namespace Inventario.Api.Data;

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }
    public string AdminUser { get; set; } = "admin";
    public string AdminPassword { get; set; } = string.Empty;
    public string AdminNombreCompleto { get; set; } = "Administrador Clínico";
}
