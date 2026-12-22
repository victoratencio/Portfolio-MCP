using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Portfolio.Api.Security;

public sealed class SecurityOptions
{
    public const string Section = "Security";

    public string ApiKey { get; init; } = "";
}

/// <summary>Rechaza las llamadas que no traen la API key en el header X-Api-Key.</summary>
public sealed class ApiKeyFilter(IOptions<SecurityOptions> options) : IEndpointFilter
{
    public const string HeaderName = "X-Api-Key";

    private readonly byte[] _expected = Hash(options.Value.ApiKey);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var received = context.HttpContext.Request.Headers[HeaderName].ToString();

        // Se comparan hashes en tiempo constante para no filtrar la clave por tiempos de respuesta.
        return CryptographicOperations.FixedTimeEquals(Hash(received), _expected)
            ? await next(context)
            : TypedResults.Unauthorized();
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
