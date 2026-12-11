# Chassis

Open-source building blocks for the business applications I build for small companies, on top of [HardSlice](https://github.com/vincentaugerot/hardslice) (.NET) and Angular.

**Status: previews coming.** The .NET libraries below are extracted from a real application, built, tested and packed by the CI of this repository. They are not published on NuGet yet: the first public previews will be `0.x`.

## .NET packages

| Package | What it does |
|---|---|
| `VincentAugerot.Chassis.Csv` | CSV files that Excel in French opens with a double click: UTF-8 with BOM, `;`, French dates and numbers, formula injection neutralized, streamed. |
| `VincentAugerot.Chassis.Email` | E-mail templates in Markdown with sandboxed Liquid variables, rendered to HTML and text, checked before saving; sending over SMTP. |
| `VincentAugerot.Chassis.Email.Resend` | Sending through the Resend API with an idempotency key; verification and reading of its webhooks. |
| `VincentAugerot.Chassis.Files` | A store of files by key, `IFileStore`, and its adapter on a local folder. |
| `VincentAugerot.Chassis.Files.S3` | The adapter of `IFileStore` on an S3 bucket. |
| `VincentAugerot.Chassis.Images` | Uploaded images read by their content and written again without metadata: a logo as PNG, a photo as JPEG with its thumbnail. |
| `VincentAugerot.Chassis.Pdf` | A small document model rendered as an A4 PDF with MigraDoc and PDFsharp 6.2.4 (MIT), the Inter font embedded. |
| `VincentAugerot.Chassis.Qr` | QR codes as SVG and PNG. |

Each package keeps the namespace and the assembly name `Chassis.*`: an application moves from a copy of the sources to the package without changing a `using`. Each one has a short README with an example in [`src/`](src/).

## Angular packages

The npm packages `@vincentaugerot/chassis-*` (design system, authentication, monitoring, exports, file uploads) will join this repository next.

## Principles

- **Runtime only.** An application built on Chassis builds, runs and deploys with public packages alone. No private tool is ever needed to keep it alive.
- **One repository, one version.** The .NET and Angular packages are released together, so a fix lands on both sides at once.
- **MIT licence.** Whoever owns an application owns everything it runs on. Every dependency is under a permissive licence, checked on the version used.

## Build

```bash
dotnet build Chassis.slnx
dotnet test --solution Chassis.slnx       # the tests of Chassis.Files.S3 need Docker
dotnet pack Chassis.slnx -c Release -o artifacts/
```

## License

[MIT](LICENSE)
