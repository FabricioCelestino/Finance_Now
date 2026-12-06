using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

[Collection("SqlServer")]
public sealed class RegisterUserUnexpectedErrorTests(SqlServerDatabaseFixture database)
{
    private const string PrivateFirstName = "CadastroPrivado";
    private const string PrivatePassword = "Vento!Semente509x";
    private const string PrivateSqlError = "UPDATE AspNetUsers SET PasswordHash = 'InternalHashValue135'";
    private const string OtherKeyName = "UX_TestRegistration_FirstName";

    [Theory]
    [InlineData("Development", "application/problem+json")]
    [InlineData("Development", "text/plain")]
    [InlineData("Production", "application/problem+json")]
    [InlineData("Production", "text/plain")]
    public async Task Unexpected_persistence_failure_returns_a_generic_problem_and_redacts_diagnostics(
        string environment, string accept)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var interceptor = new FailingInsert();
        using var capture = new CapturedLogs();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureLogging(logging => logging.AddProvider(capture));
            interceptor.Attach(builder, database.ConnectionString);
        });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Accept.ParseAdd(accept);
        var request = RegistrationTestSupport.ValidPayload();
        request["primeiroNome"] = PrivateFirstName;
        request["senha"] = PrivatePassword;
        var email = request["email"]!;
        using var response = await RegistrationTestSupport.PostAsync(client, request, cancellationToken);

        await AssertSafeProblemAsync(response, cancellationToken, email, PrivateFirstName, PrivatePassword, PrivateSqlError, "InternalHashValue135");
        Assert.Equal(1, interceptor.FailedInserts);
        Assert.Equal(0, await RegistrationTestSupport.CountAsync(database, email.ToUpperInvariant(), cancellationToken));
        AssertPrivateLogs(capture, email, PrivateFirstName, PrivatePassword, PrivateSqlError, "InternalHashValue135");
    }

    [Fact]
    public async Task A_different_unique_index_violation_returns_generic_500_instead_of_email_validation()
    {
        const string firstName = "MarcadorSqlCadastro";
        var cancellationToken = TestContext.Current.CancellationToken;
        using var capture = new CapturedLogs();
        using var baseFactory = new FinanceNowApiFactory(database.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging => logging.AddProvider(capture)));
        using var client = factory.CreateClient();
        var first = RegistrationTestSupport.ValidPayload();
        first["primeiroNome"] = firstName;
        using var accepted = await RegistrationTestSupport.PostAsync(client, first, cancellationToken);
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);

        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE UNIQUE INDEX [UX_TestRegistration_FirstName] ON dbo.AspNetUsers (FirstName)
            WHERE FirstName = N'MarcadorSqlCadastro'
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);
        try
        {
            var second = RegistrationTestSupport.ValidPayload();
            second["primeiroNome"] = firstName;
            second["senha"] = PrivatePassword;
            var email = second["email"]!;
            using var response = await RegistrationTestSupport.PostAsync(client, second, cancellationToken);

            await AssertSafeProblemAsync(response, cancellationToken, email, firstName, PrivatePassword, OtherKeyName);
            Assert.Equal(0, await RegistrationTestSupport.CountAsync(database, email.ToUpperInvariant(), cancellationToken));
            AssertPrivateLogs(capture, email, firstName, PrivatePassword);
        }
        finally
        {
            command.CommandText = "DROP INDEX [UX_TestRegistration_FirstName] ON dbo.AspNetUsers";
            await command.ExecuteNonQueryAsync(CancellationToken.None);
        }
    }

    private static async Task AssertSafeProblemAsync(
        HttpResponseMessage response, CancellationToken cancellationToken, params string[] secrets)
    {
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(body);
        Assert.Equal(500, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Não foi possível concluir a operação.", document.RootElement.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("type").GetString()));
        Assert.False(document.RootElement.TryGetProperty("errors", out _));
        foreach (var secret in secrets.Concat(new[] { "stackTrace", "AspNetUsers", "InvalidOperationException", "SqlException" }))
            Assert.DoesNotContain(secret, body, StringComparison.OrdinalIgnoreCase);
    }

    private static void AssertPrivateLogs(CapturedLogs capture, params string[] secrets)
    {
        var logs = capture.Lines.ToArray();
        Assert.NotEmpty(logs);
        Assert.All(logs, line =>
        {
            foreach (var secret in secrets)
                Assert.DoesNotContain(secret, line, StringComparison.OrdinalIgnoreCase);
        });
    }

    private sealed class FailingInsert : RegistrationInsertInterceptor
    {
        private int failedInserts;

        public int FailedInserts => Volatile.Read(ref failedInserts);

        protected override Task BeforeInsertAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref failedInserts);
            throw new InvalidOperationException(PrivateSqlError);
        }
    }

    private sealed class CapturedLogs : ILoggerProvider
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CaptureLogger(Lines);

        public void Dispose() { }

        private sealed class CaptureLogger(ConcurrentQueue<string> lines) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                lines.Enqueue(formatter(state, exception) + Environment.NewLine + exception);
        }
    }
}
