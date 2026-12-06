using System.Globalization;
using System.Text;

namespace FinanceNow.Application.Users;

internal static class UserRegistrationFields
{
    private const string EmailAtomSymbols = "!#$%&'*+-/=?^_`{|}~";

    public static string? ValidateName(string name)
    {
        var letters = name.Normalize().EnumerateRunes().ToArray();
        return letters.Length is >= 1 and <= 30 && letters.All(Rune.IsLetter)
            ? null
            : "Informe de 1 a 30 letras, sem espaços ou símbolos.";
    }

    public static string? ValidateEmail(string email)
    {
        if (email.EnumerateRunes().Count() > 50)
            return "O e-mail deve ter no máximo 50 caracteres.";

        var separator = email.IndexOf('@');
        if (separator < 1 || separator == email.Length - 1 || separator != email.LastIndexOf('@'))
            return "Informe um e-mail válido.";

        var local = email[..separator].Split('.');
        var domain = email[(separator + 1)..].Split('.');
        return local.All(IsLocalSegment) && domain.Length >= 2 && domain.All(IsDomainLabel)
            ? null
            : "Informe um e-mail válido.";
    }

    private static bool IsLocalSegment(string segment) =>
        segment.Length > 0 && segment.EnumerateRunes().All(rune =>
            Rune.IsLetterOrDigit(rune) ||
            IsCombiningMark(rune) ||
            (rune.IsAscii && EmailAtomSymbols.Contains((char)rune.Value)));

    private static bool IsDomainLabel(string label) =>
        label.Length > 0 && label[0] != '-' && label[^1] != '-' &&
        label.EnumerateRunes().All(rune => Rune.IsLetterOrDigit(rune) || rune.Value == '-');

    internal static bool IsCombiningMark(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
}
