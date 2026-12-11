# VincentAugerot.Chassis.Csv

Writes CSV files that Excel in French opens with a double click, each value in its column: UTF-8 with its BOM, the separator `;`, dates as `dd/MM/yyyy`, instants in a time zone, numbers with a decimal comma, quotes when needed. A text that would start a formula (`=`, `+`, `-`, `@`, a tab or a carriage return) is prefixed with `'`, and a `CsvText` of digits keeps its leading zeros. Rows are written as a stream, with asynchronous writes only. No dependency beyond the base class library.

```csharp
using Chassis.Csv;

CsvColumn<Customer>[] columns =
[
    new("Nom", customer => customer.Name),
    new("Code postal", customer => new CsvText(customer.PostalCode)),
    new("Créé le", customer => customer.CreatedAt),
];

response.ContentType = CsvWriter.MediaType;
response.Headers.ContentDisposition = $"attachment; filename={CsvFileNames.Of("Clients", today)}";
await CsvWriter.WriteAsync(response.Body, columns, customers, TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris"), cancellationToken);
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
