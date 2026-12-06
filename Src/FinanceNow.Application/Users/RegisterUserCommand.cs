namespace FinanceNow.Application.Users;

public sealed class RegisterUserCommand(
    string? firstName,
    string? lastName,
    string? phoneNumber,
    string? email,
    string? password)
{
    public string? FirstName { get; } = firstName;
    public string? LastName { get; } = lastName;
    public string? PhoneNumber { get; } = phoneNumber;
    public string? Email { get; } = email;
    public string? Password { get; } = password;
}
