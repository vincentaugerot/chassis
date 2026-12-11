using System.Globalization;
using System.Text;

namespace Chassis.Csv;

// The name of the file of an export, dated: its name in French reduced to lowercase letters, digits and hyphens, without accents, then
// the day of the export, such as clients-2026-12-10.csv for « Clients » on 10 December 2026. A name that keeps no letter gives export.
public static class CsvFileNames
{
    public static string Of(string name, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(name);
        var slug = new StringBuilder();
        foreach (var character in name.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsAsciiLetterOrDigit(character))
                slug.Append(char.ToLowerInvariant(character));
            else if (slug.Length > 0 && slug[^1] != '-')
                slug.Append('-');
        }

        var stem = slug.ToString().Trim('-');
        return $"{(stem.Length > 0 ? stem : "export")}-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.csv";
    }
}
