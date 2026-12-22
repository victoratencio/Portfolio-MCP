namespace Portfolio.McpServer.Client;

public sealed class PortfolioApiOptions
{
    public const string Section = "PortfolioApi";

    public string BaseUrl { get; init; } = "";

    public string ApiKey { get; init; } = "";

    /// <summary>La API key viaja en cada llamada, así que fuera de localhost se exige https.</summary>
    public bool HasValidBaseUrl() =>
        Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}
