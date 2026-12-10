namespace Inventario.Api.Security;

public static class PasswordPolicy
{
    public const int MinimumLength = 12;
    public const int MaximumLength = 128;

    public static IReadOnlyList<string> Validate(string? password)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add("La contraseña es obligatoria.");
            return errors;
        }

        if (password.Length < MinimumLength)
        {
            errors.Add($"La contraseña debe tener al menos {MinimumLength} caracteres.");
        }

        if (password.Length > MaximumLength)
        {
            errors.Add($"La contraseña no puede superar los {MaximumLength} caracteres.");
        }

        if (!password.Any(char.IsUpper))
        {
            errors.Add("La contraseña debe incluir al menos una letra mayúscula.");
        }

        if (!password.Any(char.IsLower))
        {
            errors.Add("La contraseña debe incluir al menos una letra minúscula.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add("La contraseña debe incluir al menos un dígito.");
        }

        if (password.All(char.IsLetterOrDigit))
        {
            errors.Add("La contraseña debe incluir al menos un símbolo.");
        }

        return errors;
    }
}
