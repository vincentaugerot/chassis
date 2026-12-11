using System.Text;
using Chassis.Email.Resend;

namespace Chassis.Email.Tests;

// The signature of the webhooks of Resend, through Svix. The reference request is the example of the manual
// verification of Svix (docs.svix.com, "Verifying payloads manually"): its secret, its headers, its body and its signature.
public sealed class ResendWebhookVerifierTests
{
    private const string Secret = "whsec_plJ3nmyCDGBKInavdOK15jsl";

    private const string Id = "msg_loFOjxBNrRLzqYUf";

    private const string Timestamp = "1731705121";

    private const string Signature = "v1,rAvfW3dJ/X/qxhsaXPOyyCGmRKsaKWcsNccKXlIktD0=";

    private static readonly byte[] Body = Encoding.UTF8.GetBytes("""{"event_type":"ping","data":{"success":true}}""");

    private static readonly DateTimeOffset SentAt = DateTimeOffset.FromUnixTimeSeconds(1731705121);

    private static ResendWebhookVerifier Verifier(string secret = Secret)
    {
        ResendWebhookVerifier.TryCreate(secret, out var verifier).ShouldBeTrue();
        return verifier!;
    }

    [Fact]
    public void Accepts_the_signature_of_the_reference_request_of_Svix()
    {
        Verifier().Verify(Id, Timestamp, Signature, Body, SentAt.AddSeconds(30)).ShouldBe(ResendWebhookCheck.Valid);
    }

    [Fact]
    public void Signs_as_Svix_does()
    {
        Verifier().Signature(Id, Timestamp, Body).ShouldBe(Signature);
    }

    [Fact]
    public void Accepts_the_secret_without_its_prefix()
    {
        Verifier("plJ3nmyCDGBKInavdOK15jsl").Verify(Id, Timestamp, Signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Valid);
    }

    // A body, an identifier or an instant changed on the way, or another secret, breaks the signature.
    [Fact]
    public void Refuses_a_wrong_signature()
    {
        var verifier = Verifier();

        verifier.Verify(Id, Timestamp, Signature, Encoding.UTF8.GetBytes("""{"event_type":"ping","data":{"success":false}}"""), SentAt)
            .ShouldBe(ResendWebhookCheck.Invalid);
        verifier.Verify("msg_other", Timestamp, Signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
        verifier.Verify(Id, "1731705122", Signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
        verifier.Verify(Id, Timestamp, "v1,AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=", Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
        verifier.Verify(Id, Timestamp, "v1,not base64!", Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
        verifier.Verify(Id, Timestamp, "v1,cmVzZW5k", Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
        Verifier("whsec_MfKQ9r8GKYqrTwjUPD8ILPZIo2LaLaSw").Verify(Id, Timestamp, Signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
    }

    // The signature of another version than v1 is not one of v1, even with the right bytes.
    [Fact]
    public void Reads_only_the_signatures_of_version_1()
    {
        Verifier().Verify(Id, Timestamp, "v2,rAvfW3dJ/X/qxhsaXPOyyCGmRKsaKWcsNccKXlIktD0=", Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
    }

    // Svix sends several signatures while a secret rotates: one that matches is enough, wherever it stands in the list.
    [Fact]
    public void Accepts_a_request_with_several_signatures_when_one_matches()
    {
        var verifier = Verifier();

        verifier.Verify(Id, Timestamp, $"v1,AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA= {Signature}", Body, SentAt).ShouldBe(ResendWebhookCheck.Valid);
        verifier.Verify(Id, Timestamp, $"{Signature} v2,whatever  v1,cmVzZW5k", Body, SentAt).ShouldBe(ResendWebhookCheck.Valid);
        verifier.Verify(Id, Timestamp, "v1,AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA= v1,cmVzZW5k", Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
    }

    // 5 minutes either way: a request replayed later, or from a clock ahead, is refused even with its signature.
    [Fact]
    public void Refuses_a_request_whose_instant_is_more_than_5_minutes_from_now()
    {
        var verifier = Verifier();

        verifier.Verify(Id, Timestamp, Signature, Body, SentAt.AddMinutes(5)).ShouldBe(ResendWebhookCheck.Valid);
        verifier.Verify(Id, Timestamp, Signature, Body, SentAt.AddMinutes(-5)).ShouldBe(ResendWebhookCheck.Valid);
        verifier.Verify(Id, Timestamp, Signature, Body, SentAt.AddMinutes(5).AddSeconds(1)).ShouldBe(ResendWebhookCheck.Expired);
        verifier.Verify(Id, Timestamp, Signature, Body, SentAt.AddMinutes(-5).AddSeconds(-1)).ShouldBe(ResendWebhookCheck.Expired);
    }

    [Theory]
    [InlineData(null, Timestamp, Signature)]
    [InlineData(Id, null, Signature)]
    [InlineData(Id, Timestamp, null)]
    [InlineData(" ", Timestamp, Signature)]
    public void Refuses_a_request_without_one_of_its_headers(string? id, string? timestamp, string? signature)
    {
        Verifier().Verify(id, timestamp, signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Missing);
    }

    [Theory]
    [InlineData("-1731705121")]
    [InlineData("1731705121.5")]
    [InlineData("soon")]
    [InlineData("99999999999999999999")]
    public void Refuses_an_instant_that_is_not_a_number_of_seconds(string timestamp)
    {
        Verifier().Verify(Id, timestamp, Signature, Body, SentAt).ShouldBe(ResendWebhookCheck.Invalid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("whsec_")]
    [InlineData("whsec_not base64!")]
    [InlineData("whsec_abc")]
    [InlineData("re_123456789")]
    public void Refuses_a_secret_missing_or_malformed(string? secret)
    {
        ResendWebhookVerifier.TryCreate(secret, out var verifier).ShouldBeFalse();
        verifier.ShouldBeNull();
    }
}
