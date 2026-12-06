using Xunit;

namespace FinanceNow.UnitTests.Application.Users;

public sealed class UserRegistrationFieldsTests
{
    private static readonly string[] FieldNames = ["primeiroNome", "sobrenome", "telefoneCelular", "email", "senha"];

    public static TheoryData<string, string?> MissingFields
    {
        get
        {
            var cases = new TheoryData<string, string?>();
            foreach (var fieldName in FieldNames)
            {
                cases.Add(fieldName, null);
                cases.Add(fieldName, "");
                cases.Add(fieldName, " \t\n");
            }

            return cases;
        }
    }

    public static TheoryData<string, string> InvalidNames
    {
        get
        {
            var cases = new TheoryData<string, string>();
            foreach (var fieldName in new[] { "primeiroNome", "sobrenome" })
            {
                foreach (var name in new[] { new string('X', 31), "D4vi", "Ana-Maria", "D'Ávila", "Ana Maria", "Ana\tMaria" })
                {
                    cases.Add(fieldName, name);
                }
            }

            return cases;
        }
    }

    public static TheoryData<string, string> ValidNames
    {
        get
        {
            var cases = new TheoryData<string, string>();
            foreach (var fieldName in new[] { "primeiroNome", "sobrenome" })
            {
                foreach (var name in new[] { "X", new string('X', 30), "João", "Joa\u0303o", string.Concat(Enumerable.Repeat("N\u0303", 30)) })
                {
                    cases.Add(fieldName, name);
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(MissingFields))]
    [MemberData(nameof(InvalidNames))]
    public Task MissingOrInvalidFieldIsRejectedBeforeStorage(string field, string? value) =>
        RegistrationTestData.AssertInvalidAsync(RegistrationTestData.WithField(field, value), field);

    [Theory]
    [MemberData(nameof(ValidNames))]
    public Task ValidNameBoundariesAndAccentsAreAccepted(string field, string value) =>
        RegistrationTestData.AssertAcceptedAsync(RegistrationTestData.WithField(field, value));

    [Theory]
    [InlineData("+5511987654321")]
    [InlineData("+5599887654321")]
    [InlineData("+5511787654321")]
    public Task CanonicalBrazilianMobileNumbersAreAccepted(string value) =>
        RegistrationTestData.AssertAcceptedAsync(RegistrationTestData.WithField("telefoneCelular", value));

    [Theory]
    [InlineData("11987654321")]
    [InlineData("+5411987654321")]
    [InlineData("+55987654321")]
    [InlineData("+5520987654321")]
    [InlineData("+5500987654321")]
    [InlineData("+551198765432")]
    [InlineData("+55119876543210")]
    [InlineData("+551198765432X")]
    [InlineData("+55119 7654321")]
    [InlineData("+5511687654321")]
    [InlineData("+5511700765432")]
    [InlineData("+5511٩87654321")]
    public Task InvalidBrazilianMobileNumbersAreRejected(string value) =>
        RegistrationTestData.AssertInvalidAsync(RegistrationTestData.WithField("telefoneCelular", value), "telefoneCelular");

    [Theory]
    [InlineData("marina+tag@sub.example.com")]
    [InlineData("josé@café.example.com")]
    [InlineData("jose\u0301@example.com")]
    [InlineData("a@sub-domain.example.com")]
    public Task ValidEmailSyntaxIsAccepted(string value) =>
        RegistrationTestData.AssertAcceptedAsync(RegistrationTestData.WithField("email", value));

    [Theory]
    [InlineData(" marina@example.com")]
    [InlineData("marina@exam ple.com")]
    [InlineData("marina@example.com\t")]
    [InlineData("marina")]
    [InlineData("@example.com")]
    [InlineData("marina@")]
    [InlineData("marina@@example.com")]
    [InlineData(".marina@example.com")]
    [InlineData("marina.@example.com")]
    [InlineData("ma..rina@example.com")]
    [InlineData("marina@example")]
    [InlineData("marina@.example.com")]
    [InlineData("marina@example..com")]
    [InlineData("marina@example.com.")]
    [InlineData("marina@-example.com")]
    [InlineData("marina@example-.com")]
    [InlineData("marina@---.com")]
    [InlineData("marina@exam_ple.com")]
    public Task InvalidEmailSyntaxIsRejected(string value) =>
        RegistrationTestData.AssertInvalidAsync(RegistrationTestData.WithField("email", value), "email");

    [Theory]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public async Task EmailLengthCountsUnicodeScalars(int length, bool valid)
    {
        var email = new string('a', length - 13) + "\U00010428@example.com";
        var command = RegistrationTestData.WithField("email", email);

        if (valid)
        {
            await RegistrationTestData.AssertAcceptedAsync(command);
        }
        else
        {
            await RegistrationTestData.AssertInvalidAsync(command, "email");
        }
    }
}
