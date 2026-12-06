using Xunit;

namespace FinanceNow.UnitTests.Application.Users;

public sealed class UserRegistrationPasswordTests
{
    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(25, true)]
    [InlineData(26, false)]
    public async Task PasswordLengthCountsUnicodeScalars(int length, bool valid)
    {
        var password = "Zz1!" + new string('x', length - 5) + "\U0001F31F";
        var command = RegistrationTestData.WithField("senha", password);

        if (valid)
        {
            await RegistrationTestData.AssertAcceptedAsync(command);
        }
        else
        {
            await RegistrationTestData.AssertInvalidAsync(command, "senha");
        }
    }

    [Theory]
    [InlineData("vento!cacto3sol")]
    [InlineData("VENTO!CACTO3SOL")]
    [InlineData("Vento!CactoZSol")]
    [InlineData("VentoXCacto3Sol")]
    [InlineData("11223344556677!")]
    [InlineData(" Vento!Cacto3Sol")]
    [InlineData("Vento!Cacto 3Sol")]
    [InlineData("Vento!Cacto3Sol\t")]
    [InlineData("Vento!Cacto3Sol\u00A0")]
    public Task PasswordMissingAnyRequiredClassOrContainingWhitespaceIsRejected(string password) =>
        RegistrationTestData.AssertInvalidAsync(RegistrationTestData.WithField("senha", password), "senha");

    [Theory]
    [InlineData("Vento!Cacto٣Sol")]
    [InlineData("Vento—Cacto3Sol")]
    [InlineData("Vento★Cacto3Sol")]
    [InlineData("Ávento!cacto3sol")]
    [InlineData("áVENTO!CACTO3SOL")]
    public Task UnicodeCategoriesSatisfyPasswordComposition(string password) =>
        RegistrationTestData.AssertAcceptedAsync(RegistrationTestData.WithField("senha", password));

    [Theory]
    [InlineData("Brisa!2026JOAOx")]
    [InlineData("Brisa!2026joa\u0303ox")]
    [InlineData("Brisa!2026AVILAx")]
    [InlineData("Brisa!2026A\u0301vilax")]
    public async Task FullFirstNameOrSurnameIsRejectedRegardlessOfCaseAndAccents(string password)
    {
        var command = RegistrationTestData.ValidCommand(firstName: "João", lastName: "Ávila", password: password);

        await RegistrationTestData.AssertInvalidAsync(command, "senha");
    }

    [Fact]
    public async Task APartialNameDoesNotInvalidateAnOtherwiseValidPassword()
    {
        var command = RegistrationTestData.ValidCommand(firstName: "João", lastName: "Ávila", password: "Brisa!2026Vilax");

        await RegistrationTestData.AssertAcceptedAsync(command);
    }
}
