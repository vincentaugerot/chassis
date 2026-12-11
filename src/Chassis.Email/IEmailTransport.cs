namespace Chassis.Email;

// Sends an e-mail through a provider, such as Resend, or a server of development, such as Mailpit. The idempotency key is the same at
// each attempt of the same e-mail: a provider that accepts one sends it once, however many times it is called with it.
public interface IEmailTransport
{
    // The identifier of the e-mail at the provider, or null when the provider gives none. Throws EmailTransportException when the
    // provider refuses the e-mail or cannot be reached.
    Task<string?> SendAsync(EmailMessage message, string idempotencyKey, CancellationToken cancellationToken);
}

// A refusal of the provider, or a provider out of reach. Its message never holds an address: it says what failed, for the logs.
public sealed class EmailTransportException(string message, Exception? innerException = null) : Exception(message, innerException);
