using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Portfolio.Contracts;
using Portfolio.McpServer.Client;

namespace Portfolio.McpServer.Tests;

/// <summary>Usa un cliente MCP real contra el servidor en memoria; solo la API es falsa.</summary>
public sealed class StatusToolsTests
{
    [Fact]
    public async Task Publica_la_herramienta_como_solo_lectura()
    {
        await using var factory = CreateFactory(new FakeApi(HttpStatusCode.OK));
        await using var client = await ConnectAsync(factory);

        var tool = Assert.Single(await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal("get_database_status", tool.Name);
        Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint);
    }

    [Fact]
    public async Task Consulta_la_api_con_la_clave()
    {
        var api = new FakeApi(HttpStatusCode.OK);
        await using var factory = CreateFactory(api);
        await using var client = await ConnectAsync(factory);

        var result = await client.CallToolAsync(
            "get_database_status", cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEqual(true, result.IsError);
        Assert.Contains("true", result.StructuredContent?.ToString());
        Assert.Equal("clave-de-test", api.ReceivedKey);
    }

    [Fact]
    public async Task No_expone_el_detalle_de_los_errores()
    {
        await using var factory = CreateFactory(new FakeApi(HttpStatusCode.Unauthorized));
        await using var client = await ConnectAsync(factory);

        var result = await client.CallToolAsync(
            "get_database_status", cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
        var text = Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
        Assert.Contains("unavailable", text);
        Assert.DoesNotContain("401", text);
    }

    [Theory]
    [InlineData("https://api.example.com", true)]
    [InlineData("http://localhost:5080", true)]
    [InlineData("http://api.example.com", false)]
    [InlineData("", false)]
    public void Exige_https_fuera_de_localhost(string url, bool expected) =>
        Assert.Equal(expected, new PortfolioApiOptions { BaseUrl = url }.HasValidBaseUrl());

    private static WebApplicationFactory<Program> CreateFactory(FakeApi api) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("PortfolioApi:BaseUrl", "https://api.test");
            host.UseSetting("PortfolioApi:ApiKey", "clave-de-test");
            host.ConfigureTestServices(services =>
                services.AddHttpClient<PortfolioApiClient>().ConfigurePrimaryHttpMessageHandler(() => api));
        });

    private static Task<McpClient> ConnectAsync(WebApplicationFactory<Program> factory)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri("http://localhost/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
            },
            factory.CreateClient());
        return McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);
    }

    private sealed class FakeApi(HttpStatusCode status) : HttpMessageHandler
    {
        public string? ReceivedKey { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ReceivedKey = request.Headers.GetValues("X-Api-Key").Single();
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = JsonContent.Create(new DatabaseStatus(true, DateTimeOffset.UnixEpoch)),
            });
        }
    }
}
