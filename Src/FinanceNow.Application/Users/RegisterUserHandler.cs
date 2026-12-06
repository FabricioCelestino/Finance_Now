using FinanceNow.Application.Abstractions;

namespace FinanceNow.Application.Users;

public sealed class RegisterUserHandler(IUserRegistrationStore store)
{
    private const string RequiredField = "O campo é obrigatório.";

    public async Task<RegisterUserResult> HandleAsync(
        RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        ValidateField(errors, "primeiroNome", command.FirstName, UserRegistrationFields.ValidateName);
        ValidateField(errors, "sobrenome", command.LastName, UserRegistrationFields.ValidateName);
        ValidateField(errors, "telefoneCelular", command.PhoneNumber, BrazilianMobileNumber.Validate);
        ValidateField(errors, "email", command.Email, UserRegistrationFields.ValidateEmail);

        var passwordErrors = string.IsNullOrWhiteSpace(command.Password)
            ? [RequiredField]
            : RegistrationPasswordPolicy.Validate(command.Password, command.FirstName, command.LastName);
        if (passwordErrors.Length > 0)
            errors.Add("senha", passwordErrors);

        if (errors.Count > 0)
            return new RegisterUserResult(null, errors);

        var userId = await store.CreateAsync(command, cancellationToken);
        if (userId is null)
            errors.Add("email", ["E-mail já cadastrado."]);

        return new RegisterUserResult(userId, errors);
    }

    private static void ValidateField(
        Dictionary<string, string[]> errors, string fieldName, string? value, Func<string, string?> validate)
    {
        var error = string.IsNullOrWhiteSpace(value) ? RequiredField : validate(value);
        if (error is not null)
            errors.Add(fieldName, [error]);
    }
}
