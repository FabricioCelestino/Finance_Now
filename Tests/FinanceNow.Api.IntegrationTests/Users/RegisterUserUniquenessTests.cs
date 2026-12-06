using System.Data;
using System.Net;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

[Collection("SqlServer")]
public sealed class RegisterUserUniquenessTests(SqlServerDatabaseFixture database)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_duplicate_email_does_not_replace_the_original_account(bool changeCase)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var first = RegistrationTestSupport.ValidPayload();
        var email = first["email"]!;
        var id = await CreateAsync(client, first, cancellationToken);

        var duplicate = RegistrationTestSupport.ValidPayload(changeCase ? email.ToUpperInvariant() : email);
        duplicate["primeiroNome"] = "Renata";
        using var response = await RegistrationTestSupport.PostAsync(client, duplicate, cancellationToken);

        await AssertDuplicateAsync(response, cancellationToken);
        Assert.Equal(1, await RegistrationTestSupport.CountAsync(database, email.ToUpperInvariant(), cancellationToken));
        var survivor = await RegistrationStoreAssertions.ReadAsync(database, id, cancellationToken);
        Assert.Equal(email, survivor.Email);
        Assert.Equal(first["primeiroNome"], survivor.FirstName);
    }

    [Fact]
    public async Task Canonical_unicode_equivalents_conflict_and_unaccented_email_remains_distinct()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var domain = $"{Guid.NewGuid():N}.com";
        var accentedEmail = $"josé@{domain}";
        var id = await CreateAsync(client, RegistrationTestSupport.ValidPayload(accentedEmail), cancellationToken);
        using var duplicate = await RegistrationTestSupport.PostAsync(
            client, RegistrationTestSupport.ValidPayload($"jose\u0301@{domain}"), cancellationToken);
        await AssertDuplicateAsync(duplicate, cancellationToken);

        var plainEmail = $"jose@{domain}";
        var plainId = await CreateAsync(client, RegistrationTestSupport.ValidPayload(plainEmail), cancellationToken);
        Assert.NotEqual(id, plainId);
        var original = await RegistrationStoreAssertions.ReadAsync(database, id, cancellationToken);
        var distinct = await RegistrationStoreAssertions.ReadAsync(database, plainId, cancellationToken);
        Assert.Equal(accentedEmail, original.Email);
        Assert.Equal(plainEmail, distinct.Email);
        Assert.Equal(1, await RegistrationTestSupport.CountAsync(database, accentedEmail.ToUpperInvariant(), cancellationToken));
        Assert.Equal(1, await RegistrationTestSupport.CountAsync(database, plainEmail.ToUpperInvariant(), cancellationToken));
    }

    [Fact]
    public async Task Concurrent_requests_reaching_the_insert_create_exactly_one_account()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var barrier = new InsertBarrier();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder => barrier.Attach(builder, database.ConnectionString));
        using var firstClient = factory.CreateClient();
        using var secondClient = factory.CreateClient();
        var first = RegistrationTestSupport.ValidPayload();
        var email = first["email"]!;
        var second = RegistrationTestSupport.ValidPayload(email.ToUpperInvariant());
        var responses = await Task.WhenAll(
            RegistrationTestSupport.PostAsync(firstClient, first, cancellationToken),
            RegistrationTestSupport.PostAsync(secondClient, second, cancellationToken));
        using var firstResponse = responses[0];
        using var secondResponse = responses[1];

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var rejected = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.BadRequest);
        await AssertDuplicateAsync(rejected, cancellationToken);
        Assert.Equal(2, barrier.Arrivals);
        Assert.Equal(1, await RegistrationTestSupport.CountAsync(database, email.ToUpperInvariant(), cancellationToken));
    }

    [Fact]
    public async Task Sql_server_itself_enforces_unique_normalized_email()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var id = await CreateAsync(client, RegistrationTestSupport.ValidPayload(), cancellationToken);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.AspNetUsers
                (Id, UserName, NormalizedUserName, FirstName, LastName, Email, NormalizedEmail, EmailConfirmed,
                 PhoneNumber, PhoneNumberConfirmed, PasswordHash, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            SELECT NEWID(), @newName, @newName, FirstName, LastName, Email, NormalizedEmail, EmailConfirmed,
                   PhoneNumber, PhoneNumberConfirmed, PasswordHash, TwoFactorEnabled, LockoutEnabled, AccessFailedCount
            FROM dbo.AspNetUsers WHERE Id = @id
            """;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        command.Parameters.Add("@newName", SqlDbType.NVarChar, 32).Value = Guid.NewGuid().ToString("N");

        var error = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync(cancellationToken));
        Assert.Contains(error.Number, new[] { 2601, 2627 });
        Assert.Contains("UX_AspNetUsers_NormalizedEmail", error.Message, StringComparison.Ordinal);
    }

    private static async Task<Guid> CreateAsync(
        HttpClient client, Dictionary<string, string?> payload, CancellationToken cancellationToken)
    {
        using var response = await RegistrationTestSupport.PostAsync(client, payload, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task AssertDuplicateAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        Assert.Equal(400, document.RootElement.GetProperty("status").GetInt32());
        var errors = document.RootElement.GetProperty("errors").GetProperty("email");
        Assert.Contains(errors.EnumerateArray(), error => error.GetString()?.Contains("cadastrad", StringComparison.OrdinalIgnoreCase) is true);
    }

    private sealed class InsertBarrier : RegistrationInsertInterceptor
    {
        private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int arrivals;

        public int Arrivals => Volatile.Read(ref arrivals);

        protected override Task BeforeInsertAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Increment(ref arrivals) == 2)
                ready.TrySetResult();
            return ready.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
        }
    }
}
