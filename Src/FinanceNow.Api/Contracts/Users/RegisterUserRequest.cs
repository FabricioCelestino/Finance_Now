using FinanceNow.Application.Users;

namespace FinanceNow.Api.Contracts.Users;

public sealed class RegisterUserRequest
{
    internal const string MediaType = "application/json";

    public string? PrimeiroNome { get; init; }
    public string? Sobrenome { get; init; }
    public string? TelefoneCelular { get; init; }
    public string? Email { get; init; }
    public string? Senha { get; init; }

    public RegisterUserCommand ToCommand() => new(PrimeiroNome, Sobrenome, TelefoneCelular, Email, Senha);
}
