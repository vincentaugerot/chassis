using System.Text.RegularExpressions;

namespace Chassis.Files;

// The keys that a store accepts: segments of lowercase letters, digits, dots, hyphens and underscores, separated by slashes, such as
// fleet/2026/12/0193a6c2-7b1e-7c3d-9f00-5e1b2c3d4e5f.jpg. Neither an empty segment nor a segment of dots, so that a key never leaves
// the folder of a local store, and the same key names the same object in every store.
public static partial class FileKeys
{
    // The longest key: S3 accepts 1,024 bytes, and a path of the local folder stays far under the limits of every system.
    public const int MaxLength = 512;

    public static bool IsValid(string? key) =>
        key is { Length: > 0 and <= MaxLength } && KeyPattern().IsMatch(key)
        && key.Split('/').All(segment => segment.Trim('.').Length > 0);

    // Throws for a key that IsValid refuses, with the reason.
    public static void Check(string key)
    {
        if (!IsValid(key))
            throw new ArgumentException(
                $"The key '{key}' is not a key of a file store: segments of lowercase letters, digits, '.', '-' and '_', separated by '/', "
                + $"{MaxLength} characters at most, none of dots only.",
                nameof(key));
    }

    [GeneratedRegex("^[a-z0-9._-]+(/[a-z0-9._-]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
