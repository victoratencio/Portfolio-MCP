using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
using Portfolio.Api.Security;
using Portfolio.Contracts;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Render indica el puerto con la variable PORT.
if (builder.Configuration["PORT"] is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Falta ConnectionStrings__DefaultConnection.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddScoped<IDatabaseProbe, DatabaseProbe>();

builder.Services.AddOptions<SecurityOptions>()
    .BindConfiguration(SecurityOptions.Section)
    .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey), "Falta Security__ApiKey.")
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// Público y sin acceso a la base: lo usa el health check de Render.
app.MapGet("/health", () => Results.Text("ok"));

// Todo lo que cuelga de /api exige la API key.
var api = app.MapGroup("/api").AddEndpointFilter<ApiKeyFilter>();

api.MapGet("/status/database", async (IDatabaseProbe probe, TimeProvider clock, CancellationToken ct) =>
    new DatabaseStatus(await probe.CanConnectAsync(ct), clock.GetUtcNow()));

app.Run();

public partial class Program;
