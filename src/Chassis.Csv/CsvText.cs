namespace Chassis.Csv;

// A code made of digits that Excel would read as a number, such as a postal code, a SIRET or a phone number typed without spaces: Excel
// would drop the 0 of 01000 and show 12345678900012 as 1,23E+13. CsvWriter writes it ="01000", a formula whose only content is the
// literal of its digits, which Excel shows as the text 01000: nothing else can run. A value that is not digits alone, or longer than
// the 255 characters of a literal of Excel, is written as any text, neutralized when it would start a formula.
public readonly record struct CsvText(string? Value)
{
    public const int MaxLiteralLength = 255;

    internal bool IsDigitsAlone => Value is { Length: > 0 and <= MaxLiteralLength } value && value.All(char.IsAsciiDigit);
}
