using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chassis.Email.Resend;

// An event that a webhook of Resend delivers, read from its body once its signature is checked (ResendWebhookVerifier), such as
// {"type":"email.bounced","created_at":"...","data":{"email_id":"...","bounce":{"type":"Permanent","subType":"General","message":"..."}}}.
// Type: the type of the event, such as email.bounced. CreatedAt: the instant of the fact, such as the bounce. EmailId: the identifier
// of the e-mail at Resend, the one its sending returned, for the events of an e-mail. Bounce: the bounce of an email.bounced.
public sealed record ResendWebhookEvent(string Type, DateTimeOffset? CreatedAt, string? EmailId, ResendBounce? Bounce)
{
    public const string EmailBounced = "email.bounced";

    // The recipient marked the e-mail as spam.
    public const string EmailComplained = "email.complained";

    // The event of the body given, or null for a body that is not the JSON of an event.
    public static ResendWebhookEvent? Parse(ReadOnlySpan<byte> body)
    {
        try
        {
            var payload = JsonSerializer.Deserialize<Payload>(body);
            return string.IsNullOrWhiteSpace(payload?.Type)
                ? null
                : new ResendWebhookEvent(payload.Type, payload.CreatedAt, payload.Data?.EmailId, payload.Data?.Bounce);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Payload(
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("created_at")] DateTimeOffset? CreatedAt,
        [property: JsonPropertyName("data")] PayloadData? Data);

    private sealed record PayloadData(
        [property: JsonPropertyName("email_id")] string? EmailId,
        [property: JsonPropertyName("bounce")] ResendBounce? Bounce);
}

// The bounce of an e-mail, as Resend describes it. Type: Permanent or Temporary. SubType: such as General, Suppressed or
// MessageRejected. Message: the answer of the server of the recipient, which may name its address.
public sealed record ResendBounce(
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("subType")] string? SubType,
    [property: JsonPropertyName("message")] string? Message)
{
    // "Permanent (General): <message>", what is known of it.
    public string Describe()
    {
        var kind = string.Join(" ", new[] { Type, string.IsNullOrWhiteSpace(SubType) ? null : $"({SubType})" }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
        var message = Message?.Trim();
        return (kind.Length, string.IsNullOrEmpty(message)) switch
        {
            (0, true) => "",
            (0, false) => message!,
            (_, true) => kind,
            _ => $"{kind}: {message}",
        };
    }
}
