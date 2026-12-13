# Changelog

All the packages of this repository share one version. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

A change to a package adds its line under `Unreleased`. A release moves those lines under `## <version> - <date>`, whose section becomes the notes of its GitHub release ([docs/releasing.md](docs/releasing.md)).

## Unreleased

The first public preview. The packages come from a real application, where they run with the tests kept here. The API may still change between previews.

### .NET packages (.NET 10)

- `VincentAugerot.Chassis.Csv`: CSV files that Excel in French opens with a double click, UTF-8 with BOM, separator `;`, French dates and numbers, formula injection neutralized, written as a stream.
- `VincentAugerot.Chassis.Email`: e-mail templates in Markdown with sandboxed Liquid variables, rendered to HTML and text, checked before they are saved; sending over SMTP.
- `VincentAugerot.Chassis.Email.Resend`: sending through the Resend API with an idempotency key; verification and reading of its webhooks.
- `VincentAugerot.Chassis.Files`: `IFileStore`, a store of files by key, and its adapter on a local folder.
- `VincentAugerot.Chassis.Files.S3`: the adapter of `IFileStore` on an S3 bucket.
- `VincentAugerot.Chassis.Images`: PNG, JPEG and WebP images read by their content and written again without metadata, a logo as PNG, a photo as JPEG with its thumbnail. HEIC is not decoded on Linux.
- `VincentAugerot.Chassis.Pdf`: a small document model rendered as an A4 PDF with MigraDoc and PDFsharp, pinned to 6.2.4, the last version under MIT; the Inter font is embedded.
- `VincentAugerot.Chassis.Qr`: QR codes as SVG and PNG.

### Angular packages (Angular 22)

- `@vincentaugerot/chassis-auth`: the session that the API keeps in a cookie, the guards of the pages, the endpoints of the sign-in, the invitations and the passwords; helpers for the tests in `/testing`.
- `@vincentaugerot/chassis-monitoring`: Sentry started from the settings that the API writes in the page, with the identifier of the member and no other personal data.
- `@vincentaugerot/chassis-export`: the link that downloads the CSV export of a list with its current filters.
- `@vincentaugerot/chassis-files`: photos reduced and compressed in the browser without their metadata, sent with new attempts when the network fails, and shown as a thumbnail that opens the photo.

### Repository

- Every package, .NET and npm, carries the same version, that of the git tag.
- Every dependency, direct and transitive, is checked against a list of permissive licences on the version used.
- `SECURITY.md` says how to report a vulnerability privately.
