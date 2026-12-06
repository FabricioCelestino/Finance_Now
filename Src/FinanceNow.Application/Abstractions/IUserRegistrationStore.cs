using FinanceNow.Application.Users;

namespace FinanceNow.Application.Abstractions;

public interface IUserRegistrationStore
{
    Task<Guid?> CreateAsync(RegisterUserCommand command, CancellationToken cancellationToken);
}
