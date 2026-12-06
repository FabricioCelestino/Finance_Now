using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

[Collection("SqlServer")]
public sealed class RegisterUserTests(SqlServerDatabaseFixture database)
{
    [Fact]
    public async Task The_registered_user_stores_only_the_hash_of_the_original_password()
    {
        var request = RegistrationTestSupport.ValidPayload();
        request["senha"] = "Vento!Cacto2026e\u0301";
        await AssertPersistedAsync(request);
    }

    [Fact]
    public async Task An_email_of_fifty_scalars_may_have_fifty_one_utf16_units()
    {
        var email = new string('a', 37) + "\U00010428@example.com";
        var request = RegistrationTestSupport.ValidPayload(email);
        await AssertPersistedAsync(request);
    }

    [Fact]
    public async Task An_Arabic_Indic_decimal_digit_satisfies_the_password_digit_rule()
    {
        var request = RegistrationTestSupport.ValidPayload();
        request["senha"] = "Vento!Cacto\u0663Sol";
        await AssertPersistedAsync(request);
    }

    private async Task AssertPersistedAsync(Dictionary<string, string?> request)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        using var response = await RegistrationTestSupport.PostAsync(client, request, cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(json);
        var id = body.RootElement.GetProperty("id").GetGuid();

        var email = request["email"]!;
        var originalPassword = request["senha"]!;
        var account = await RegistrationStoreAssertions.ReadAsync(database, id, cancellationToken);
        Assert.Equal(request["primeiroNome"]!.Normalize(), account.FirstName);
        Assert.Equal(request["sobrenome"]!.Normalize(), account.LastName);
        Assert.Equal(request["telefoneCelular"], account.PhoneNumber);
        Assert.Equal(email, account.Email);
        Assert.Equal(1, await RegistrationTestSupport.CountAsync(database, email.Normalize().ToUpperInvariant(), cancellationToken));
        Assert.NotEqual(originalPassword, account.PasswordHash);
        Assert.DoesNotContain(originalPassword, json);
        Assert.DoesNotContain(account.PasswordHash, json);

        var verifier = new PasswordHasher<object>();
        var user = new object();
        Assert.NotEqual(PasswordVerificationResult.Failed,
            verifier.VerifyHashedPassword(user, account.PasswordHash, originalPassword));
        if (originalPassword != originalPassword.Normalize())
            Assert.Equal(PasswordVerificationResult.Failed,
                verifier.VerifyHashedPassword(user, account.PasswordHash, originalPassword.Normalize()));
    }
}
