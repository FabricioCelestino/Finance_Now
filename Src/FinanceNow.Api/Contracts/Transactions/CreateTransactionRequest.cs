using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using FinanceNow.Application.Transactions;
using FinanceNow.Domain.Transactions;

namespace FinanceNow.Api.Contracts.Transactions;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateTransactionRequest : IValidatableObject
{
    [Required]
    public string? Descricao { get; init; }

    [Required]
    public decimal? Valor { get; init; }

    [Required]
    public string? Tipo { get; init; }

    [Required]
    public string? DataVencimento { get; init; }

    [Required]
    public int? CategoriaId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Descricao is not null && string.IsNullOrWhiteSpace(Descricao))
            yield return Invalid("A descrição deve ser preenchida.", nameof(Descricao));

        if (Valor is { } amount)
        {
            if (amount <= 0 || amount > 9999999999999999.99m)
                yield return Invalid("O valor deve estar entre 0,01 e 9999999999999999,99.", nameof(Valor));
            else if (GetScale(amount) > 2)
                yield return Invalid("O valor deve ter no máximo duas casas decimais.", nameof(Valor));
        }

        if (Tipo is not null && Tipo is not ("receita" or "despesa"))
            yield return Invalid("O tipo deve ser receita ou despesa.", nameof(Tipo));

        if (DataVencimento is not null && !TryParseDueDate(DataVencimento, out _))
            yield return Invalid("A data de vencimento deve ser uma data real no formato YYYY-MM-DD.", nameof(DataVencimento));

        if (CategoriaId is <= 0)
            yield return Invalid("A categoria deve ser informada por um identificador positivo.", nameof(CategoriaId));
    }

    public CreateFinancialTransactionCommand ToCommand()
    {
        _ = TryParseDueDate(DataVencimento!, out var dueDate);
        var type = Tipo == "receita" ? TransactionType.Receita : TransactionType.Despesa;
        return new(Descricao, Valor, dueDate, type, CategoriaId);
    }

    private static bool TryParseDueDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static int GetScale(decimal value) =>
        (decimal.GetBits(value)[3] >> 16) & 0x7F;

    private static ValidationResult Invalid(string message, string member) => new(message, [member]);
}
