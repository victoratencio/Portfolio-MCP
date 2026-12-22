using System.Net.Http.Json;
using Portfolio.Contracts;

namespace Portfolio.McpServer.Client;

/// <summary>Único punto de acceso a la API: las herramientas no usan HttpClient directamente.</summary>
public sealed class PortfolioApiClient(HttpClient http)
{
    public async Task<DatabaseStatus> GetDatabaseStatusAsync(CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<DatabaseStatus>("/api/status/database", cancellationToken)
        ?? throw new HttpRequestException("La API devolvió una respuesta vacía.");
}
