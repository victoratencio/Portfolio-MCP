// Despliega una imagen en un servicio de Render y espera a que quede activa.
//
// Variables de entorno:
//   RENDER_API_KEY     clave de la API de Render
//   RENDER_SERVICE_ID  servicio a desplegar (srv-...)
//   IMAGE              imagen con su tag o digest
//   SET_<NOMBRE>       opcionales: cada una se guarda en Render como <NOMBRE>
//   RENDER_API_BASE    opcional: otra URL base, para pruebas
//
// Nunca imprime las respuestas de Render: la de variables incluye el valor guardado.

using System.Collections;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

string[] failed = ["build_failed", "update_failed", "pre_deploy_failed", "canceled", "deactivated"];
const string Prefix = "SET_";

try
{
    var service = Required("RENDER_SERVICE_ID");
    var image = Required("IMAGE");
    var baseUrl = Environment.GetEnvironmentVariable("RENDER_API_BASE") ?? "https://api.render.com";

    using var http = new HttpClient { BaseAddress = new Uri($"{baseUrl}/v1/services/{service}/") };
    http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Required("RENDER_API_KEY"));

    // Se validan todas antes de guardar la primera, para no dejar el servicio a medio configurar.
    var settings = Environment.GetEnvironmentVariables().Cast<DictionaryEntry>()
        .Where(e => ((string)e.Key).StartsWith(Prefix, StringComparison.Ordinal))
        .Select(e => (Name: ((string)e.Key)[Prefix.Length..], Value: Required((string)e.Key)))
        .OrderBy(s => s.Name, StringComparer.Ordinal)
        .ToList();

    foreach (var (name, value) in settings)
    {
        await SendAsync(http, HttpMethod.Put, $"env-vars/{name}", new JsonObject { ["value"] = value });
        Console.WriteLine($"Variable guardada: {name}");
    }

    var (code, deploy) = await SendAsync(http, HttpMethod.Post, "deploys", new JsonObject { ["imageUrl"] = image });
    var id = (string?)deploy?["id"]
        ?? throw new DeployException($"Render respondió {(int)code} sin el ID del deploy; puede haber quedado en cola. Revisá el panel.");
    Console.WriteLine($"Deploy {id} iniciado: {image}");

    var deadline = DateTime.UtcNow.AddMinutes(10);
    string? last = null;
    while (DateTime.UtcNow < deadline)
    {
        var (_, current) = await SendAsync(http, HttpMethod.Get, $"deploys/{id}");
        var status = (string?)current?["status"];
        if (status != last)
        {
            Console.WriteLine($"Estado: {status}");
            last = status;
        }

        if (status == "live")
        {
            return 0;
        }

        if (failed.Contains(status))
        {
            throw new DeployException($"El deploy terminó en {status}. El detalle está en los logs de Render.");
        }

        await Task.Delay(TimeSpan.FromSeconds(5));
    }

    throw new DeployException("El deploy no terminó en 10 minutos.");
}
catch (Exception ex) when (ex is DeployException or HttpRequestException or TaskCanceledException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static string Required(string name) =>
    Environment.GetEnvironmentVariable(name) is { } value && !string.IsNullOrWhiteSpace(value)
        ? value
        : throw new DeployException($"Falta la variable {name}.");

static async Task<(HttpStatusCode Code, JsonNode? Body)> SendAsync(
    HttpClient http, HttpMethod method, string path, JsonObject? body = null)
{
    using var request = new HttpRequestMessage(method, path);
    if (body is not null)
    {
        request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    }

    using var response = await http.SendAsync(request);
    if (!response.IsSuccessStatusCode)
    {
        throw new DeployException($"Render respondió {(int)response.StatusCode} a {method} {path}.");
    }

    var text = await response.Content.ReadAsStringAsync();
    return (response.StatusCode, string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text));
}

sealed class DeployException(string message) : Exception(message);
