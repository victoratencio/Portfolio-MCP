using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Portfolio.McpServer.Client;
using Portfolio.McpServer.Tools;

var builder = WebApplication.CreateBuilder(args);

// Render indica el puerto con la variable PORT.
if (builder.Configuration["PORT"] is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddOptions<PortfolioApiOptions>()
    .BindConfiguration(PortfolioApiOptions.Section)
    .Validate(o => o.HasValidBaseUrl(), "PortfolioApi__BaseUrl debe usar https (http solo en localhost).")
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey), "Falta PortfolioApi__ApiKey.")
    .ValidateOnStart();

builder.Services.AddHttpClient<PortfolioApiClient>((services, http) =>
{
    var options = services.GetRequiredService<IOptions<PortfolioApiOptions>>().Value;
    http.BaseAddress = new Uri(options.BaseUrl);
    http.DefaultRequestHeaders.Add("X-Api-Key", options.ApiKey);
    // La API puede tardar cerca de un minuto en despertar en el plan free de Render.
    http.Timeout = TimeSpan.FromSeconds(90);
});

// El endpoint es público: un límite global evita que agoten la cuota gratuita.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("mcp", limiter =>
    {
        limiter.PermitLimit = 60;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

// El transporte HTTP es stateless por defecto: no pierde sesiones si Render duerme el servicio.
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<StatusTools>();

var app = builder.Build();

app.UseRateLimiter();

app.MapGet("/health", () => Results.Text("ok"));
app.MapMcp("/mcp").RequireRateLimiting("mcp");

app.Run();

public partial class Program;
