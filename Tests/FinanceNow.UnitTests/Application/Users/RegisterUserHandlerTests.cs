using FinanceNow.Application.Users;
using Xunit;

namespace FinanceNow.UnitTests.Application.Users;

public sealed class RegisterUserHandlerTests
{
    [Fact]
    public async Task ValidSubmissionReachesTheStoreOnceWithTheOriginalPasswordAndCancellationToken()
    {
        const string originalPassword = "Zz!343cafe\u0301Silvestre";
        var command = RegistrationTestData.ValidCommand(password: originalPassword);
        var store = new RecordingUserRegistrationStore();
        var handler = new RegisterUserHandler(store);
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await handler.HandleAsync(command, cancellationToken);

        Assert.Equal(store.UserId, result.UserId);
        Assert.Empty(result.Errors);
        var saved = Assert.Single(store.Calls);
        Assert.Equal(command.FirstName, saved.Command.FirstName);
        Assert.Equal(command.LastName, saved.Command.LastName);
        Assert.Equal(command.PhoneNumber, saved.Command.PhoneNumber);
        Assert.Equal(command.Email, saved.Command.Email);
        Assert.Equal(originalPassword, saved.Command.Password);
        Assert.Equal(cancellationToken, saved.CancellationToken);
    }

    [Fact]
    public async Task DuplicateReportedByTheStoreBecomesAnEmailValidationResult()
    {
        var store = new RecordingUserRegistrationStore { UserId = null };
        var handler = new RegisterUserHandler(store);

        var result = await handler.HandleAsync(RegistrationTestData.ValidCommand(), TestContext.Current.CancellationToken);

        Assert.Null(result.UserId);
        Assert.Single(store.Calls);
        var messages = Assert.Single(result.Errors, error => error.Key == "email").Value;
        Assert.Contains(messages, message => message.Contains("já cadastrado", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("primeiroNome", "Marina1")]
    [InlineData("sobrenome", "Da Costa")]
    [InlineData("telefoneCelular", "+5421987654321")]
    [InlineData("email", "@example.com")]
    [InlineData("senha", "Short1!")]
    public Task InvalidFieldPreventsAnyCallToTheStore(string field, string value) =>
        RegistrationTestData.AssertInvalidAsync(RegistrationTestData.WithField(field, value), field);
}
