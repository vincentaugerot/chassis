namespace Chassis.Csv;

// A column of a CSV: its header, as the first line writes it, such as « Ville », and the value of a row in it, such as row => row.City.
// The value is typed, never formatted by the caller: CsvWriter writes a date, a number or a boolean in the French format, and a text as
// it is, neutralized when it would start a formula.
public sealed record CsvColumn<TRow>(string Header, Func<TRow, object?> Value);
