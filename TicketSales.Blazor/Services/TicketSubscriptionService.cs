using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace TicketSales.Blazor.Services;

/// <summary>
/// Подписка на GraphQL события onTicketSold / onTicketRefunded по протоколу graphql-transport-ws.
/// Работает в браузере через ClientWebSocket и автоматически переподключается.
/// </summary>
public sealed class TicketSubscriptionService : IDisposable
{
    private const string SoldSubscription = """
        subscription OnTicketSold {
          onTicketSold {
            ticketId trainNumber carriageNumber seatNumber price soldAt passengerFullName sellerFullName message
          }
        }
        """;

    private const string RefundedSubscription = """
        subscription OnTicketRefunded {
          onTicketRefunded {
            ticketId trainNumber carriageNumber seatNumber price soldAt passengerFullName sellerFullName message
          }
        }
        """;

    private readonly string _wsUri;
    private readonly CancellationTokenSource _lifetimeCts = new();
    private Task? _loopTask;
    private ClientWebSocket? _activeSocket;

    public List<TicketEventItem> Events { get; } = new();
    public bool IsConnected { get; private set; }
    public string StatusText { get; private set; } = "Подключение к подпискам…";

    public event Action? Changed;
    public event Action<TicketEventItem>? EventReceived;

    public TicketSubscriptionService(IConfiguration configuration)
    {
        var httpUrl = configuration["GraphQlUrl"] ?? "http://localhost:5070/graphql";
        var uri = new Uri(httpUrl);
        var scheme = uri.Scheme == "https" ? "wss" : "ws";
        _wsUri = $"{scheme}://{uri.Authority}{uri.PathAndQuery}";
    }

    public void EnsureStarted()
    {
        _loopTask ??= Task.Run(() => SupervisorLoopAsync(_lifetimeCts.Token));
    }

    public void RequestReconnect()
    {
        try
        {
            _activeSocket?.Abort();
            _activeSocket?.Dispose();
        }
        catch
        {
            // Сокет уже закрыт — цикл переподключения это обработает.
        }
    }

    public void ClearEvents()
    {
        Events.Clear();
        Changed?.Invoke();
    }

    private async Task SupervisorLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var ws = new ClientWebSocket();
                ws.Options.AddSubProtocol("graphql-transport-ws");
                _activeSocket = ws;

                SetState(false, "Подключение к WebSocket подпискам…");
                await ws.ConnectAsync(new Uri(_wsUri), ct);
                await SendAsync(ws, new { type = "connection_init" }, ct);

                // Ожидаем connection_ack
                using var ackCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                ackCts.CancelAfter(TimeSpan.FromSeconds(10));
                while (true)
                {
                    using var ackDoc = await ReceiveJsonAsync(ws, ackCts.Token);
                    var type = ackDoc.RootElement.TryGetProperty("type", out var t) ? t.GetString() : null;
                    if (type == "connection_ack") break;
                    if (type == "ping")
                        await SendAsync(ws, new { type = "pong" }, ct);
                    if (type == "error" || type == "close")
                        throw new InvalidOperationException("Сервер отклонил подключение подписки.");
                }

                await SendAsync(ws, new
                {
                    id = "sold",
                    type = "subscribe",
                    payload = new { query = SoldSubscription }
                }, ct);

                await SendAsync(ws, new
                {
                    id = "refunded",
                    type = "subscribe",
                    payload = new { query = RefundedSubscription }
                }, ct);

                SetState(true, "Подписка активна: onTicketSold, onTicketRefunded");

                while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    using var doc = await ReceiveJsonAsync(ws, ct);
                    var type = doc.RootElement.TryGetProperty("type", out var t) ? t.GetString() : null;

                    switch (type)
                    {
                        case "next":
                            HandleNext(doc.RootElement);
                            break;
                        case "ping":
                            await SendAsync(ws, new { type = "pong" }, ct);
                            break;
                        case "error":
                            SetState(true, "Ошибка подписки на сервере.");
                            break;
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                SetState(false, $"Соединение прервано ({ex.Message}). Переподключение…");
            }
            finally
            {
                SetState(false, "Переподключение к WebSocket подпискам…");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(4), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void HandleNext(JsonElement root)
    {
        if (!root.TryGetProperty("payload", out var payload)) return;
        if (!payload.TryGetProperty("data", out var data)) return;

        string? kind = null;
        string? label = null;
        JsonElement itemEl;

        if (data.TryGetProperty("onTicketSold", out itemEl) && itemEl.ValueKind == JsonValueKind.Object)
        {
            kind = "sold";
            label = "Продан билет";
        }
        else if (data.TryGetProperty("onTicketRefunded", out itemEl) && itemEl.ValueKind == JsonValueKind.Object)
        {
            kind = "refunded";
            label = "Возврат билета";
        }
        else
        {
            return;
        }

        var dto = itemEl.Deserialize<TicketOperationResult>(GraphQlClient.JsonOptions);
        if (dto is null) return;

        var evt = new TicketEventItem(kind, label, DateTime.Now, dto, itemEl.GetRawText());
        Events.Insert(0, evt);
        if (Events.Count > 100) Events.RemoveRange(100, Events.Count - 100);

        Changed?.Invoke();
        EventReceived?.Invoke(evt);
    }

    private void SetState(bool connected, string status)
    {
        IsConnected = connected;
        StatusText = status;
        Changed?.Invoke();
    }

    private static async Task SendAsync(ClientWebSocket ws, object message, CancellationToken ct)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(message, GraphQlClient.JsonOptions);
        await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
    }

    private static async Task<JsonDocument> ReceiveJsonAsync(ClientWebSocket ws, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        WebSocketReceiveResult result;
        do
        {
            result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            if (result.MessageType == WebSocketMessageType.Close)
                throw new WebSocketException("WebSocket закрыт сервером.");
            ms.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);

        ms.Position = 0;
        return JsonDocument.Parse(ms);
    }

    public void Dispose()
    {
        _lifetimeCts.Cancel();
        _activeSocket?.Abort();
        _activeSocket?.Dispose();
        _lifetimeCts.Dispose();
    }
}
