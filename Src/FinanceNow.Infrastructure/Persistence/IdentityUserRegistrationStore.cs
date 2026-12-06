using FinanceNow.Application.Abstractions;
using FinanceNow.Application.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FinanceNow.Infrastructure.Persistence;

internal sealed class IdentityUserRegistrationStore(UserManager<FinanceNowIdentityUser> users)
    : IUserRegistrationStore
{
    public async Task<Guid?> CreateAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var id = Guid.NewGuid();
        var user = new FinanceNowIdentityUser
        {
            Id = id,
            UserName = id.ToString("N"),
            FirstName = command.FirstName!.Normalize(),
            LastName = command.LastName!.Normalize(),
            PhoneNumber = command.PhoneNumber,
            Email = command.Email
        };

        try
        {
            var result = await users.CreateAsync(user, command.Password!);
            if (result.Succeeded)
                return id;

            if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail)))
                return null;

            throw new InvalidOperationException("Não foi possível persistir a conta no Identity.");
        }
        catch (DbUpdateException exception) when (ViolatesUniqueEmailIndex(exception))
        {
            // The database arbitrates concurrent requests that both passed Identity's lookup.
            return null;
        }
    }

    private static bool ViolatesUniqueEmailIndex(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException &&
        sqlException.Errors.Cast<SqlError>().Any(error =>
            error.Number is 2601 or 2627 &&
            error.Message.Contains($"'{FinanceNowDbContext.UniqueEmailIndex}'", StringComparison.Ordinal));
}
