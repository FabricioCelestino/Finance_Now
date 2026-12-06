using System.Text;

namespace FinanceNow.Application.Users;

internal static class RegistrationPasswordPolicy
{
    public static string[] Validate(string password, string? firstName, string? lastName)
    {
        var characters = password.EnumerateRunes().ToArray();
        var errors = new List<string>();
        if (characters.Length is < 15 or > 25)
            errors.Add("A senha deve ter entre 15 e 25 caracteres.");
        if (characters.Any(Rune.IsWhiteSpace))
            errors.Add("A senha não pode conter espaços.");
        if (!characters.Any(Rune.IsUpper))
            errors.Add("A senha deve conter uma letra maiúscula.");
        if (!characters.Any(Rune.IsLower))
            errors.Add("A senha deve conter uma letra minúscula.");
        if (!characters.Any(Rune.IsDigit))
            errors.Add("A senha deve conter um algarismo.");
        if (!characters.Any(character => Rune.IsPunctuation(character) || Rune.IsSymbol(character)))
            errors.Add("A senha deve conter um símbolo ou sinal de pontuação como caractere especial.");

        var comparablePassword = Fold(password);
        if (ContainsName(comparablePassword, firstName) || ContainsName(comparablePassword, lastName))
            errors.Add("A senha não pode conter o primeiro nome ou o sobrenome.");

        return [.. errors];
    }

    private static bool ContainsName(string password, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var comparableName = Fold(name);
        return comparableName.Length > 0 && password.Contains(comparableName, StringComparison.Ordinal);
    }

    private static string Fold(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var rune in value.Normalize(NormalizationForm.FormD).EnumerateRunes())
        {
            if (!UserRegistrationFields.IsCombiningMark(rune))
                result.Append(rune);
        }

        return result.ToString().ToUpperInvariant();
    }
}
