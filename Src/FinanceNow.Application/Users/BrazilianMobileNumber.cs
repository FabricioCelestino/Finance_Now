namespace FinanceNow.Application.Users;

internal static class BrazilianMobileNumber
{
    // Códigos nacionais da Anatel e faixas de SMP terrestre do art. 12 da Resolução 749,
    // conforme a referência de 23/11/2026 em specs/002-cadastro-usuario/research.md.
    private static readonly HashSet<int> AreaCodes =
    [
        11, 12, 13, 14, 15, 16, 17, 18, 19, 21, 22, 24, 27, 28,
        31, 32, 33, 34, 35, 37, 38, 41, 42, 43, 44, 45, 46, 47, 48, 49,
        51, 53, 54, 55, 61, 62, 63, 64, 65, 66, 67, 68, 69,
        71, 73, 74, 75, 77, 79, 81, 82, 83, 84, 85, 86, 87, 88, 89,
        91, 92, 93, 94, 95, 96, 97, 98, 99
    ];

    public static string? Validate(string number) =>
        IsValid(number) ? null : "Informe um celular brasileiro válido com +55, DDD e nove dígitos locais.";

    private static bool IsValid(string number)
    {
        if (number.Length != 14 || !number.StartsWith("+55", StringComparison.Ordinal))
            return false;

        var digits = number.AsSpan(3);
        if (digits.ContainsAnyExceptInRange('0', '9'))
            return false;

        var areaCode = (digits[0] - '0') * 10 + (digits[1] - '0');
        var local = digits[2..];
        return AreaCodes.Contains(areaCode) &&
               local[0] is '7' or '8' or '9' &&
               !local.StartsWith("700", StringComparison.Ordinal);
    }
}
