using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Portfolio.Contracts;
using Portfolio.McpServer.Client;

namespace Portfolio.McpServer.Tools;

[McpServerToolType]
public sealed class StatusTools(PortfolioApiClient api, ILogger<StatusTools> logger)
{
    [McpServerTool(Name = "get_database_status", ReadOnly = true, UseStructuredContent = true)]
    [Description("Checks whether the portfolio API can reach its SQL Server database.")]
    public async Task<DatabaseStatus> GetDatabaseStatus(CancellationToken cancellationToken)
    {
        try
        {
            return await api.GetDatabaseStatusAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // El detalle queda en el log; al cliente solo le llega un mensaje genérico.
            logger.LogError(ex, "No se pudo consultar la API");
            throw new McpException("The portfolio API is unavailable. It may be waking up; try again in a minute.");
        }
    }
}
