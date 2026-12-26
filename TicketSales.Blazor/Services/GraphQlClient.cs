using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TicketSales.Blazor.Services;

public class GraphQlException : Exception
{
    public GraphQlException(string message) : base(message) { }
}

public class GraphQlClient
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly JsonSerializerOptions PrettyOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly HttpClient _http;
    private readonly string _endpoint;

    public GraphQlClient(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _endpoint = configuration["GraphQlUrl"] ?? "http://localhost:5070/graphql";
    }

    public string Endpoint => _endpoint;

    public string WsEndpoint
    {
        get
        {
            var uri = new Uri(_endpoint);
            var scheme = uri.Scheme == "https" ? "wss" : "ws";
            return $"{scheme}://{uri.Authority}{uri.PathAndQuery}";
        }
    }

    public string LastQuery { get; private set; } = string.Empty;
    public string LastVariables { get; private set; } = string.Empty;
    public string LastResponse { get; private set; } = string.Empty;
    public string LastOperationName { get; private set; } = string.Empty;
    public DateTime? LastExecutedAt { get; private set; }
    public bool LastSucceeded { get; private set; }
    public event Action? InspectorChanged;

    public async Task<T> SendAsync<T>(string operationName, string query, object? variables = null, CancellationToken ct = default)
    {
        LastOperationName = operationName;
        LastQuery = query.Trim();
        LastVariables = variables is null ? "{}" : JsonSerializer.Serialize(variables, PrettyOptions);
        LastExecutedAt = DateTime.Now;
        LastSucceeded = false;
        InspectorChanged?.Invoke();

        var body = new { operationName, query, variables };
        HttpResponseMessage response;
        try
        {
            response = await _http.PostAsJsonAsync(_endpoint, body, JsonOptions, ct);
        }
        catch (Exception ex)
        {
            LastResponse = $"Ошибка соединения: {ex.Message}";
            LastSucceeded = false;
            InspectorChanged?.Invoke();
            throw new GraphQlException($"Не удалось подключиться к GraphQL-серверу ({_endpoint}). Проверьте, что сервер GraphQL запущен. {ex.Message}");
        }

        using (response)
        {
            var raw = await response.Content.ReadAsStringAsync(ct);
            LastResponse = FormatJson(raw);

            if (!response.IsSuccessStatusCode)
            {
                LastSucceeded = false;
                InspectorChanged?.Invoke();
                throw new GraphQlException($"GraphQL-сервер вернул HTTP {(int)response.StatusCode}.");
            }

            try
            {
                using var doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;

                if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
                {
                    var messages = errors.EnumerateArray()
                        .Select(e => e.TryGetProperty("message", out var m) ? m.GetString() ?? m.GetRawText() : e.GetRawText());
                    throw new GraphQlException(string.Join(Environment.NewLine, messages));
                }

                if (!root.TryGetProperty("data", out var data) || data.ValueKind == JsonValueKind.Null)
                {
                    throw new GraphQlException("Сервер вернул пустой ответ (поле data отсутствует или null).");
                }

                var result = data.Deserialize<T>(JsonOptions);
                if (result is null)
                    throw new GraphQlException("Не удалось прочитать данные из ответа GraphQL.");

                LastSucceeded = true;
                InspectorChanged?.Invoke();
                return result;
            }
            catch (GraphQlException)
            {
                LastSucceeded = false;
                InspectorChanged?.Invoke();
                throw;
            }
            catch (JsonException ex)
            {
                LastSucceeded = false;
                InspectorChanged?.Invoke();
                throw new GraphQlException($"Ошибка разбора ответа GraphQL: {ex.Message}");
            }
        }
    }

    private static string FormatJson(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            return JsonSerializer.Serialize(doc.RootElement, PrettyOptions);
        }
        catch
        {
            return raw;
        }
    }

    public static string FormatPrice(decimal value) => value.ToString("N0") + " ₽";
}
