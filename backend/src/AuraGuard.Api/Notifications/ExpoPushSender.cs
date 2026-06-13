using System.Text;
using System.Text.Json;

namespace AuraGuard.Api.Notifications;

public interface IPushSender
{
    Task SendAsync(IReadOnlyList<string> expoPushTokens, string title, string body, object? data = null, CancellationToken ct = default);
}

/// <summary>
/// Sends notifications through the Expo Push service, which fans out to FCM and APNs.
/// https://docs.expo.dev/push-notifications/sending-notifications/
/// </summary>
public class ExpoPushSender(HttpClient http, ILogger<ExpoPushSender> logger) : IPushSender
{
    private const string Endpoint = "https://exp.host/--/api/v2/push/send";

    public async Task SendAsync(
        IReadOnlyList<string> expoPushTokens, string title, string body, object? data = null, CancellationToken ct = default)
    {
        if (expoPushTokens.Count == 0)
        {
            return;
        }

        var messages = expoPushTokens.Select(token => new
        {
            to = token,
            title,
            body,
            sound = "default",
            data,
        });

        var payload = new StringContent(JsonSerializer.Serialize(messages), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(Endpoint, payload, ct);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Expo push send failed ({Status}): {Detail}", response.StatusCode, detail);
        }
    }
}
