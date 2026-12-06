using Microsoft.AspNetCore.Identity;

namespace FinanceNow.Infrastructure.Persistence;

public sealed class FinanceNowIdentityUser : IdentityUser<Guid>
{
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
}
