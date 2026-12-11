using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Chassis.Email.Resend;

// Sends through the HTTP API of Resend, POST /emails, with the idempotency key in the header Idempotency-Key:
// Resend sends one e-mail per key over 24 hours, however many times it receives it. The sending domain, verified at Resend, holds the
// region of the sending, such as eu-west-1. The client is given by its caller, such as IHttpClientFactory, with its timeout.
public sealed class ResendEmailTransport(HttpClient http, string apiKey, Uri? endpoint = null) : IEmailTransport
{
    public static readonly Uri DefaultEndpoint = new("https://api.resend.com/emails");

    // A key holds 256 characters at most for Resend.
    public const int MaxIdempotencyKeyLength = 256;

    public async Task<string?> SendAsync(EmailMessage message, string idempotencyKey, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        if (idempotencyKey.Length > MaxIdempotencyKeyLength)
            throw new ArgumentException($"An idempotency key holds {MaxIdempotencyKeyLength} characters at most for Resend.", nameof(idempotencyKey));

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint ?? DefaultEndpoint)
        {
            Content = JsonContent.Create(new SendRequest(
                message.From, [message.To], message.Subject, message.Html, message.Text, message.ReplyTo is null ? null : [message.ReplyTo])),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new EmailTransportException("Resend is out of reach.", exception);
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                var sent = await response.Content.ReadFromJsonAsync<SendResponse>(cancellationToken);
                return sent?.Id;
            }

            // The error of Resend names its kind and says what failed, such as a domain not verified: never an address.
            var error = await ReadErrorAsync(response, cancellationToken);
            throw new EmailTransportException($"Resend refused the e-mail with {(int)response.StatusCode}: {error}");
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var error = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
            return error is null ? "no description" : $"{error.Name}, {error.Message}";
        }
        catch (System.Text.Json.JsonException)
        {
            return "an answer that is not JSON";
        }
    }

    private sealed record SendRequest(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("to")] string[] To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("html")] string Html,
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("reply_to"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? ReplyTo);

    private sealed record SendResponse([property: JsonPropertyName("id")] string? Id);

    private sealed record ErrorResponse(
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("message")] string? Message);
}
