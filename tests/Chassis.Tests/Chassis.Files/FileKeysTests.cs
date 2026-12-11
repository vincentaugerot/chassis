using Chassis.Files;

namespace Chassis.Files.Tests;

public sealed class FileKeysTests
{
    [Theory]
    [InlineData("fleet/2026/12/0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f.jpg")]
    [InlineData("a")]
    [InlineData("contracts/2026/01/x_y.tar.gz")]
    [InlineData("a/.hidden")]
    public void Accepts_segments_of_lowercase_letters_digits_dots_hyphens_and_underscores(string key)
    {
        FileKeys.IsValid(key).ShouldBeTrue();
        Should.NotThrow(() => FileKeys.Check(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/fleet/a.jpg")]
    [InlineData("fleet/")]
    [InlineData("fleet//a.jpg")]
    [InlineData("fleet/../../etc/passwd")]
    [InlineData("fleet/./a.jpg")]
    [InlineData("..")]
    [InlineData("Fleet/a.jpg")]
    [InlineData("fleet\\a.jpg")]
    [InlineData("fleet/a b.jpg")]
    [InlineData("fleet/é.jpg")]
    public void Refuses_a_key_that_could_leave_the_store_or_name_another_object(string? key)
    {
        FileKeys.IsValid(key).ShouldBeFalse();
    }

    [Fact]
    public void Refuses_a_key_longer_than_its_maximum()
    {
        FileKeys.IsValid(new string('a', FileKeys.MaxLength)).ShouldBeTrue();
        FileKeys.IsValid(new string('a', FileKeys.MaxLength + 1)).ShouldBeFalse();
        Should.Throw<ArgumentException>(() => FileKeys.Check(new string('a', FileKeys.MaxLength + 1)));
    }
}
