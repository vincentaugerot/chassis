using System.Text;
using global::Chassis.Csv;

namespace Chassis.Csv.Tests;

public sealed class CsvWriterTests
{
    private sealed record Row(string? Name, decimal? Amount, DateOnly? Day, DateTimeOffset? At, bool? Paid);

    private static readonly IReadOnlyList<CsvColumn<Row>> Columns =
    [
        new("Nom", row => row.Name),
        new("Montant", row => row.Amount),
        new("Jour", row => row.Day),
        new("Instant", row => row.At),
        new("Payé", row => row.Paid),
    ];

    private static readonly TimeZoneInfo Paris = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    private static async IAsyncEnumerable<T> Stream<T>(params T[] items)
    {
        foreach (var item in items)
        {
            await Task.Yield();
            yield return item;
        }
    }

    private static async Task<byte[]> WriteAsync(params Row[] rows)
    {
        using var output = new MemoryStream();
        await CsvWriter.WriteAsync(output, Columns, Stream(rows), Paris, TestContext.Current.CancellationToken);
        return output.ToArray();
    }

    [Fact]
    public async Task Starts_with_the_BOM_of_UTF8_then_the_header_separated_by_semicolons()
    {
        var bytes = await WriteAsync();

        bytes[..3].ShouldBe(new byte[] { 0xEF, 0xBB, 0xBF });
        Encoding.UTF8.GetString(bytes[3..]).ShouldBe("Nom;Montant;Jour;Instant;Payé\r\n");
    }

    [Fact]
    public async Task Writes_each_row_on_its_line_with_dates_and_numbers_in_French()
    {
        var bytes = await WriteAsync(
            new Row("Maçonnerie Dupont", 1234.5m, new DateOnly(2026, 12, 10), new DateTimeOffset(2026, 12, 10, 13, 5, 0, TimeSpan.Zero), true),
            new Row(null, -12m, null, null, false));

        Encoding.UTF8.GetString(bytes[3..]).ShouldBe(
            "Nom;Montant;Jour;Instant;Payé\r\n"
            + "Maçonnerie Dupont;1234,5;10/12/2026;10/12/2026 14:05;Oui\r\n"
            + ";-12;;;Non\r\n");
    }

    [Fact]
    public async Task Never_closes_the_stream_it_writes_to()
    {
        using var output = new MemoryStream();

        await CsvWriter.WriteAsync(output, Columns, Stream<Row>(), cancellationToken: TestContext.Current.CancellationToken);

        output.CanWrite.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Dupont; fils", "\"Dupont; fils\"")]
    [InlineData("L'atelier \"Martin\"", "\"L'atelier \"\"Martin\"\"\"")]
    [InlineData("12 rue des Lilas\nBâtiment B", "\"12 rue des Lilas\nBâtiment B\"")]
    [InlineData("ligne\r\nsuivante", "\"ligne\r\nsuivante\"")]
    [InlineData(" espace autour ", "\" espace autour \"")]
    [InlineData("Sans rien", "Sans rien")]
    [InlineData("", "")]
    public void Quotes_a_cell_that_needs_it_and_doubles_its_quotes(string text, string cell)
    {
        CsvWriter.Cell(text).ShouldBe(cell);
    }

    [Theory]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+33 6 12 34 56 78", "'+33 6 12 34 56 78")]
    [InlineData("-2+3", "'-2+3")]
    [InlineData("@SUM(A1:A2)", "'@SUM(A1:A2)")]
    [InlineData("\t=1", "'\t=1")]
    [InlineData("=HYPERLINK(\"http://x\";\"clic\")", "\"'=HYPERLINK(\"\"http://x\"\";\"\"clic\"\")\"")]
    [InlineData("a=b", "a=b")]
    public void Neutralizes_a_text_that_would_start_a_formula(string text, string cell)
    {
        CsvWriter.Cell(text).ShouldBe(cell);
    }

    [Theory]
    [InlineData("01000", "\"=\"\"01000\"\"\"")]
    [InlineData("12345678900012", "\"=\"\"12345678900012\"\"\"")]
    [InlineData("04 78 12 34 56", "04 78 12 34 56")]
    [InlineData("+33612345678", "'+33612345678")]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Keeps_a_code_of_digits_alone_a_text_that_Excel_never_reads_as_a_number(string? code, string cell)
    {
        CsvWriter.Cell(new CsvText(code)).ShouldBe(cell);
    }

    [Fact]
    public void Writes_a_code_of_digits_longer_than_a_literal_of_Excel_as_a_text()
    {
        var digits = new string('1', CsvText.MaxLiteralLength + 1);

        CsvWriter.Cell(new CsvText(digits)).ShouldBe(digits);
    }

    [Fact]
    public void Keeps_a_negative_number_a_number()
    {
        CsvWriter.Cell(-1.25m).ShouldBe("-1,25");
        CsvWriter.Cell(-3).ShouldBe("-3");
    }

    [Fact]
    public void Writes_numbers_with_a_decimal_comma_and_no_group_separator()
    {
        CsvWriter.Cell(1234567.89m).ShouldBe("1234567,89");
        CsvWriter.Cell(0.5d).ShouldBe("0,5");
        CsvWriter.Cell(42L).ShouldBe("42");
    }

    [Fact]
    public void Writes_dates_times_and_instants_as_Excel_in_French_reads_them()
    {
        CsvWriter.Cell(new DateOnly(2026, 1, 5)).ShouldBe("05/01/2026");
        CsvWriter.Cell(new TimeOnly(8, 30)).ShouldBe("08:30");
        CsvWriter.Cell(new DateTime(2026, 7, 14, 9, 0, 0)).ShouldBe("14/07/2026 09:00");
        CsvWriter.Cell(new DateTimeOffset(2026, 7, 14, 22, 30, 0, TimeSpan.Zero), Paris).ShouldBe("15/07/2026 00:30");
        CsvWriter.Cell(new DateTimeOffset(2026, 7, 14, 22, 30, 0, TimeSpan.Zero)).ShouldBe("14/07/2026 22:30");
    }

    [Fact]
    public void Writes_nothing_for_null_and_Oui_or_Non_for_a_boolean()
    {
        CsvWriter.Cell(null).ShouldBe("");
        CsvWriter.Cell(true).ShouldBe("Oui");
        CsvWriter.Cell(false).ShouldBe("Non");
    }

    [Fact]
    public void Neutralizes_another_value_written_as_a_text()
    {
        CsvWriter.Cell(new Uri("https://lefebvre.test/clients")).ShouldBe("https://lefebvre.test/clients");
        CsvWriter.Cell(DayOfWeek.Monday).ShouldBe("Monday");
    }

    [Fact]
    public async Task Refuses_a_CSV_without_column()
    {
        await Should.ThrowAsync<ArgumentException>(() =>
            CsvWriter.WriteAsync(new MemoryStream(), Array.Empty<CsvColumn<Row>>(), Stream<Row>(),
                cancellationToken: TestContext.Current.CancellationToken));
    }

    // A response of ASP.NET Core refuses a synchronous write: the writer never makes one, not even when it disposes.
    [Fact]
    public async Task Writes_asynchronously_only()
    {
        var output = new AsynchronousOnlyStream();

        await CsvWriter.WriteAsync(output, Columns, Stream(new Row(new string('x', 40_000), 1m, null, null, null)),
            cancellationToken: TestContext.Current.CancellationToken);

        output.Written.ShouldBeGreaterThan(40_000);
    }

    private sealed class AsynchronousOnlyStream : Stream
    {
        public long Written { get; private set; }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Written += buffer.Length;
            return ValueTask.CompletedTask;
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override Task FlushAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new InvalidOperationException("Synchronous operations are disallowed.");

        public override void Flush() => throw new InvalidOperationException("Synchronous operations are disallowed.");

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
