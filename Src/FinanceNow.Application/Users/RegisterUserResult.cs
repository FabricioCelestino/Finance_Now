namespace FinanceNow.Application.Users;

public sealed record RegisterUserResult(Guid? UserId, IReadOnlyDictionary<string, string[]> Errors);
