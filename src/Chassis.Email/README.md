# VincentAugerot.Chassis.Email

Renders the templates of e-mails and sends them. A template is a subject and a body written in Markdown with Liquid variables (`{{ nom }}`, `{{ client.ville }}`), rendered by [Fluid](https://github.com/sebastienros/fluid) in its sandbox: it reaches only the data given to it. The body becomes HTML inside a simple layout (name or logo, main color, footer) and plain text. Values are escaped, never read as Markdown or HTML. `Check` lists the problems of a template edited by a person before it is saved. `SmtpEmailTransport` sends to a development server such as Mailpit; `ReservedEmailDomains` recognizes the domains reserved for tests (RFC 2606 and 6761).

```csharp
using Chassis.Email;

var renderer = new EmailTemplateRenderer();
var email = renderer.Render(
    "Invitation à rejoindre {{ entreprise }}",
    "Bonjour {{ nom }},\n\n[Accepter l'invitation]({{ lien }})",
    new Dictionary<string, object?> { ["entreprise"] = "Acme", ["nom"] = "Camille", ["lien"] = "https://app.example.com/invitation" },
    new EmailLayout("Acme", "#c2410c", Footer: "1 rue du Port\n44000 Nantes"));

IEmailTransport transport = new SmtpEmailTransport("localhost", 1025);
await transport.SendAsync(
    new EmailMessage("Acme <no-reply@example.com>", "camille@example.com", email.Subject, email.Html, email.Text),
    idempotencyKey: "invitation-42", cancellationToken);
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
