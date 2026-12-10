using Inventario.Api.Security;

namespace Inventario.Api.Tests;

public sealed class PasswordSecurityTests
{
    [Fact]
    public void PasswordPolicy_AceptaPasswordCompleta()
    {
        var errores = PasswordPolicy.Validate("ClaveSegura#2026");

        Assert.Empty(errores);
    }

    [Theory]
    [InlineData("corta#1A", "al menos 12")]
    [InlineData("clavesegura#2026", "mayúscula")]
    [InlineData("CLAUSEGURA#2026", "minúscula")]
    [InlineData("ClaveSegura#Solo", "dígito")]
    [InlineData("ClaveSegura2026", "símbolo")]
    public void PasswordPolicy_RechazaPasswordIncompleta(string password, string fragmentoError)
    {
        var errores = PasswordPolicy.Validate(password);

        Assert.Contains(errores, x => x.Contains(fragmentoError, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void PasswordPolicy_RechazaPasswordVacia()
    {
        var errores = PasswordPolicy.Validate(" ");

        Assert.Single(errores);
    }

    [Fact]
    public void Pbkdf2_HashYVerify_Funcionan()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("ClaveSegura#2026");

        Assert.StartsWith("pbkdf2-sha256$210000$", hash);
        Assert.True(hasher.Verify("ClaveSegura#2026", hash));
        Assert.False(hasher.Verify("ClaveIncorrecta#2026", hash));
    }

    [Fact]
    public void Pbkdf2_GeneraSalDistinta()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash1 = hasher.Hash("ClaveSegura#2026");
        var hash2 = hasher.Hash("ClaveSegura#2026");

        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.Verify("ClaveSegura#2026", hash1));
        Assert.True(hasher.Verify("ClaveSegura#2026", hash2));
    }

    [Theory]
    [InlineData("")]
    [InlineData("texto-invalido")]
    [InlineData("pbkdf2-sha256$abc$sal$hash")]
    [InlineData("pbkdf2-sha256$210000$no-base64$no-base64")]
    public void Pbkdf2_RechazaHashMalformado(string hash)
    {
        var hasher = new Pbkdf2PasswordHasher();

        Assert.False(hasher.Verify("ClaveSegura#2026", hash));
    }
}
