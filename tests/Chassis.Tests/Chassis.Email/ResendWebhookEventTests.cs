using System.Text;
using Chassis.Email.Resend;

namespace Chassis.Email.Tests;

// The events of the webhooks of Resend, read from their body: the examples of the documentation of Resend (resend.com/docs/webhooks).
public sealed class ResendWebhookEventTests
{
    [Fact]
    public void Reads_a_bounce_with_its_email_its_instant_and_its_reason()
    {
        var parsed = Parse("""
            {
              "type": "email.bounced",
              "created_at": "2026-11-22T23:41:12.126Z",
              "data": {
                "broadcast_id": "8b146471-e88e-4322-86af-016cd36fd216",
                "created_at": "2026-11-22T23:41:11.894Z",
                "email_id": "56761188-7520-42d8-8898-ff6fc54ce618",
                "from": "Acme <onboarding@resend.dev>",
                "to": ["delivered@resend.dev"],
                "subject": "Sending this example",
                "bounce": {
                  "message": "The recipient's email address is on the suppression list because it has a recent history of producing hard bounces.",
                  "subType": "Suppressed",
                  "type": "Permanent"
                },
                "tags": { "category": "confirm_email" }
              }
            }
            """);

        parsed.ShouldNotBeNull();
        parsed.Type.ShouldBe(ResendWebhookEvent.EmailBounced);
        parsed.CreatedAt.ShouldBe(new DateTimeOffset(2026, 11, 22, 23, 41, 12, 126, TimeSpan.Zero));
        parsed.EmailId.ShouldBe("56761188-7520-42d8-8898-ff6fc54ce618");
        parsed.Bounce.ShouldNotBeNull();
        parsed.Bounce.Describe().ShouldBe(
            "Permanent (Suppressed): The recipient's email address is on the suppression list because it has a recent history of producing hard bounces.");
    }

    [Fact]
    public void Reads_a_complaint_without_bounce()
    {
        var parsed = Parse("""
            {"type":"email.complained","created_at":"2026-02-22T23:41:12.126Z","data":{"email_id":"56761188-7520-42d8-8898-ff6fc54ce618","to":["delivered@resend.dev"]}}
            """);

        parsed.ShouldNotBeNull();
        parsed.Type.ShouldBe(ResendWebhookEvent.EmailComplained);
        parsed.EmailId.ShouldBe("56761188-7520-42d8-8898-ff6fc54ce618");
        parsed.Bounce.ShouldBeNull();
    }

    [Fact]
    public void Reads_an_event_of_another_kind_without_email()
    {
        var parsed = Parse("""{"type":"domain.updated","created_at":"2026-02-22T23:41:12.126Z","data":{"id":"d91cd9bd"}}""");

        parsed.ShouldNotBeNull();
        parsed.Type.ShouldBe("domain.updated");
        parsed.EmailId.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"data":{"email_id":"re_1"}}""")]
    [InlineData("""{"type":"email.bounced","created_at":"yesterday"}""")]
    public void Reads_no_event_from_a_body_that_is_not_one(string body)
    {
        Parse(body).ShouldBeNull();
    }

    [Theory]
    [InlineData("Permanent", "General", "550 5.1.1 Unknown User", "Permanent (General): 550 5.1.1 Unknown User")]
    [InlineData("Temporary", null, " Mailbox full ", "Temporary: Mailbox full")]
    [InlineData(null, null, "550 5.1.1 Unknown User", "550 5.1.1 Unknown User")]
    [InlineData("Permanent", "General", null, "Permanent (General)")]
    [InlineData(null, null, null, "")]
    public void Describes_a_bounce_with_what_is_known_of_it(string? type, string? subType, string? message, string described)
    {
        new ResendBounce(type, subType, message).Describe().ShouldBe(described);
    }

    private static ResendWebhookEvent? Parse(string body) => ResendWebhookEvent.Parse(Encoding.UTF8.GetBytes(body));
}
