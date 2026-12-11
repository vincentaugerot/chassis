# VincentAugerot.Chassis.Email.Resend

Sends the e-mails of [Chassis.Email](https://www.nuget.org/packages/VincentAugerot.Chassis.Email) through the HTTP API of [Resend](https://resend.com), with an idempotency key so that a retried e-mail leaves once. Verifies the signature of the Resend webhooks (Svix headers, 5 minutes of tolerance) and reads their events, such as a bounce or a complaint.

```csharp
using Chassis.Email;
using Chassis.Email.Resend;

IEmailTransport transport = new ResendEmailTransport(httpClient, apiKey);
var id = await transport.SendAsync(message, idempotencyKey: "email-42", cancellationToken);

// In the endpoint of the webhook:
if (ResendWebhookVerifier.TryCreate(webhookSecret, out var verifier)
    && verifier!.Verify(request.Headers["svix-id"], request.Headers["svix-timestamp"], request.Headers["svix-signature"], body, DateTimeOffset.UtcNow) == ResendWebhookCheck.Valid
    && ResendWebhookEvent.Parse(body) is { Type: ResendWebhookEvent.EmailBounced } bounced)
{
    // Mark the e-mail bounced.EmailId as bounced.
}
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
