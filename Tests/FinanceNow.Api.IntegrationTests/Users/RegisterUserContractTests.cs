using System.Net;
using System.Text.Json;
using Xunit;

namespace FinanceNow.Api.IntegrationTests.Users;

[Collection("SqlServer")]
public sealed class RegisterUserContractTests(SqlServerDatabaseFixture database)
{
    [Fact]
    public async Task A_successful_registration_returns_only_its_id_and_location()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var factory = new FinanceNowApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        using var response = await RegistrationTestSupport.PostAsync(
            client, RegistrationTestSupport.ValidPayload(), cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var property = Assert.Single(body.RootElement.EnumerateObject());
        Assert.Equal("id", property.Name);
        var id = property.Value.GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.NotNull(response.Headers.Location);
        Assert.False(response.Headers.Location.IsAbsoluteUri);
        Assert.Equal($"/api/usuarios/{id:D}", response.Headers.Location.OriginalString);
    }
}
