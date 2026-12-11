namespace Chassis.Email;

// The domains that no real mailbox ever holds, reserved for tests and documentation by RFC 2606 and RFC 6761: the top-level domains
// test, example, invalid and localhost, and example.com, example.net and example.org, with their subdomains. An e-mail sent there
// through a provider bounces, and a bounce harms the reputation of the sending domain: the application keeps it instead.
public static class ReservedEmailDomains
{
    private static readonly string[] TopLevelDomains = ["test", "example", "invalid", "localhost"];

    private static readonly string[] SecondLevelDomains = ["example.com", "example.net", "example.org"];

    // Whether the domain of an address, after its last @, is one of them or one of their subdomains, without regard to case or to a
    // final dot. False for an address without domain: the provider refuses it.
    public static bool Contains(string? address)
    {
        var at = address?.LastIndexOf('@') ?? -1;
        if (at < 0)
            return false;
        var domain = address![(at + 1)..].Trim().TrimEnd('>').TrimEnd('.').ToLowerInvariant();
        if (domain.Length == 0)
            return false;
        return TopLevelDomains.Any(reserved => domain == reserved || domain.EndsWith("." + reserved, StringComparison.Ordinal))
            || SecondLevelDomains.Any(reserved => domain == reserved || domain.EndsWith("." + reserved, StringComparison.Ordinal));
    }
}
