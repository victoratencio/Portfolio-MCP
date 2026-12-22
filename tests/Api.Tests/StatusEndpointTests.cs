using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Api.Data;
using Portfolio.Contracts;

namespace Portfolio.Api.Tests;

public sealed class StatusEndpointTests
{
    private const string ApiKey = "clave-de-test";

    [Fact]
    public async Task Health_no_pide_api_key()
    {
        await using var factory = CreateFactory(databaseAvailable: false);

        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("clave-incorrecta")]
    public async Task Api_rechaza_clave_ausente_o_incorrecta(string? key)
    {
        await using var factory = CreateFactory(databaseAvailable: true);
        var client = factory.CreateClient();
        if (key is not null)
        {
            client.DefaultRequestHeaders.Add("X-Api-Key", key);
        }

        var response = await client.GetAsync("/api/status/database", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Api_informa_el_estado_de_la_base(bool available)
    {
        await using var factory = CreateFactory(available);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);

        var status = await client.GetFromJsonAsync<DatabaseStatus>(
            "/api/status/database", TestContext.Current.CancellationToken);

        Assert.Equal(available, status?.Available);
    }

    private static WebApplicationFactory<Program> CreateFactory(bool databaseAvailable) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("ConnectionStrings:DefaultConnection", "Server=no-se-usa");
            host.UseSetting("Security:ApiKey", ApiKey);
            host.ConfigureTestServices(services =>
                services.AddScoped<IDatabaseProbe>(_ => new FakeProbe(databaseAvailable)));
        });

    private sealed class FakeProbe(bool available) : IDatabaseProbe
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Task.FromResult(available);
    }
}
