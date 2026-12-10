namespace Inventario.Api.Domain.Entities;

public sealed class RefreshToken
{
    public long Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiraEn { get; set; }
    public DateTimeOffset? RevocadoEn { get; set; }
    public string? ReemplazadoPorTokenHash { get; set; }
    public string? CreadoPorIp { get; set; }
    public string? RevocadoPorIp { get; set; }
    public string? MotivoRevocacion { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
