using Chassis.Email;

namespace Chassis.Email.Tests;

// The domains reserved for tests by RFC 2606 and RFC 6761, which no real mailbox holds.
public sealed class ReservedEmailDomainsTests
{
    [Theory]
    [InlineData("gerant@lefebvre.test")]
    [InlineData("camille@test")]
    [InlineData("camille@EXAMPLE.COM")]
    [InlineData("camille@mail.example.org")]
    [InlineData("camille@example.net.")]
    [InlineData("camille@site.example")]
    [InlineData("camille@nowhere.invalid")]
    [InlineData("camille@app.localhost")]
    [InlineData("Camille <camille@example.com>")]
    public void Contains_an_address_in_a_reserved_domain_or_one_of_its_subdomains(string address)
    {
        ReservedEmailDomains.Contains(address).ShouldBeTrue();
    }

    [Theory]
    [InlineData("camille@gmail.com")]
    [InlineData("camille@lefebvre-location.fr")]
    [InlineData("camille@example.co")]
    [InlineData("camille@myexample.com")]
    [InlineData("camille@contest")]
    [InlineData("camille@test.fr")]
    [InlineData("camille")]
    [InlineData("camille@")]
    [InlineData("")]
    [InlineData(null)]
    public void Does_not_contain_a_real_domain_nor_an_address_without_domain(string? address)
    {
        ReservedEmailDomains.Contains(address).ShouldBeFalse();
    }
}
