# VincentAugerot.Chassis.Pdf

Renders a small model of a document as an A4 PDF, inside the process: a header with the logo or the name of the company and the title of the document, blocks of fields, paragraphs and tables of lines with an optional total, and a footer on every page with its text and « Page x sur y ». Built on MigraDoc and PDFsharp, pinned to 6.2.4, the last version under the MIT licence. The font Inter (SIL Open Font License 1.1) is embedded, so that a container without any font renders the same document.

```csharp
using Chassis.Pdf;

IPdfRenderer renderer = new PdfRenderer();
var pdf = renderer.Render(new PdfDocumentModel(
    new PdfHeader("Acme", ["1 rue du Port\n44000 Nantes"], Logo: null, "Facture", "N° F-0042", "9 décembre 2026", "#c2410c"),
    [
        new PdfFields([new("Client", "Garage Martin")]),
        new PdfTable(
            [new("Désignation", 3), new("Montant", 1, PdfAlignment.Right)],
            [["Location d'une remorque", "120,00 €"]],
            new PdfTotal("Total TTC", "120,00 €")),
    ],
    new PdfFooter("Acme SARL, capital de 10 000 €")));
```

Part of [Chassis](https://github.com/vincentaugerot/chassis), runtime libraries extracted from a real application. MIT licence.
