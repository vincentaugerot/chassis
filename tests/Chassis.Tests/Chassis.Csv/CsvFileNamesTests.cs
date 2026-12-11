using global::Chassis.Csv;

namespace Chassis.Csv.Tests;

public sealed class CsvFileNamesTests
{
    private static readonly DateOnly Day = new(2026, 12, 10);

    [Theory]
    [InlineData("Clients", "clients-2026-12-10.csv")]
    [InlineData("Locations en cours", "locations-en-cours-2026-12-10.csv")]
    [InlineData("Matériel à réviser !", "materiel-a-reviser-2026-12-10.csv")]
    [InlineData("  Parc / Engins  ", "parc-engins-2026-12-10.csv")]
    [InlineData("« »", "export-2026-12-10.csv")]
    public void Names_the_file_after_the_export_and_its_day(string name, string fileName)
    {
        CsvFileNames.Of(name, Day).ShouldBe(fileName);
    }
}
