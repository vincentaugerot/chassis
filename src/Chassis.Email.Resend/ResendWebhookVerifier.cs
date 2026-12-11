using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Chassis.Email.Resend;

// Checks that a request of a webhook comes from Resend, as Resend signs it through Svix: the headers svix-id,
// svix-timestamp and svix-signature, the latter a list of signatures separated by spaces, each "v1,<base64>", the HMAC-SHA256 of
// "<svix-id>.<svix-timestamp>.<body>" under the secret of the webhook, "whsec_<base64>" decoded from base64. A request is valid when
// one of its signatures matches, compared in constant time, and its instant is within Tolerance of now, so that a request captured
// on the way is not replayed later. The body is checked as its bytes arrived, before any reading of its JSON.
public sealed class ResendWebhookVerifier
{
    public const string IdHeader = "svix-id";

    public const string TimestampHeader = "svix-timestamp";

    public const string SignatureHeader = "svix-signature";

    // The prefix of the secret that Resend shows on the page of a webhook.
    public const string SecretPrefix = "whsec_";

    // The gap allowed between the instant of the request and now, either way.
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    private const string Version = "v1";

    private readonly byte[] _key;

    private ResendWebhookVerifier(byte[] key) => _key = key;

    // The verifier of the secret given, "whsec_" followed by its key in base64, as Resend shows it (the prefix may be left out), or
    // false for a secret missing or not of that form.
    public static bool TryCreate(string? secret, out ResendWebhookVerifier? verifier)
    {
        verifier = null;
        var text = secret?.Trim() ?? "";
        if (text.StartsWith(SecretPrefix, StringComparison.Ordinal))
            text = text[SecretPrefix.Length..];
        if (text.Length == 0)
            return false;
        try
        {
            var key = Convert.FromBase64String(text);
            if (key.Length == 0)
                return false;
            verifier = new ResendWebhookVerifier(key);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    // Whether the request whose headers and body are given comes from Resend at an instant near now.
    public ResendWebhookCheck Verify(string? id, string? timestamp, string? signatures, ReadOnlySpan<byte> body, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(timestamp) || string.IsNullOrWhiteSpace(signatures))
            return ResendWebhookCheck.Missing;
        if (!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            || seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            return ResendWebhookCheck.Invalid;
        if ((now - DateTimeOffset.FromUnixTimeSeconds(seconds)).Duration() > Tolerance)
            return ResendWebhookCheck.Expired;

        var expected = Sign(id, timestamp, body);
        foreach (var signature in signatures.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var comma = signature.IndexOf(',', StringComparison.Ordinal);
            if (comma < 0 || !signature.AsSpan(0, comma).SequenceEqual(Version))
                continue;
            var candidate = new byte[expected.Length];
            if (Convert.TryFromBase64String(signature[(comma + 1)..], candidate, out var written)
                && written == expected.Length
                && CryptographicOperations.FixedTimeEquals(candidate, expected))
                return ResendWebhookCheck.Valid;
        }

        return ResendWebhookCheck.Invalid;
    }

    // The signature "v1,<base64>" of the body under this secret, as Resend sends it: for the tests of a receiver.
    public string Signature(string id, string timestamp, ReadOnlySpan<byte> body) =>
        $"{Version},{Convert.ToBase64String(Sign(id, timestamp, body))}";

    private byte[] Sign(string id, string timestamp, ReadOnlySpan<byte> body)
    {
        var prefix = Encoding.UTF8.GetBytes($"{id}.{timestamp}.");
        var content = new byte[prefix.Length + body.Length];
        prefix.CopyTo(content, 0);
        body.CopyTo(content.AsSpan(prefix.Length));
        return HMACSHA256.HashData(_key, content);
    }
}

// How a request of a webhook stands against its signature.
public enum ResendWebhookCheck
{
    // Signed by Resend, at an instant within the tolerance.
    Valid,

    // A header of the signature is missing.
    Missing,

    // Its instant is too far from now: a request replayed, or a clock that drifts.
    Expired,

    // No signature matches, or its instant is not a number of seconds.
    Invalid,
}
