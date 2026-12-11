namespace Chassis.Email;

// An e-mail ready to leave: its sender and its recipient as RFC 5322 addresses, such as "Acme <no-reply@example.com>", its
// subject, and its body twice, in HTML and in plain text, for the clients that read only one of them.
public sealed record EmailMessage(string From, string To, string Subject, string Html, string Text, string? ReplyTo = null);
