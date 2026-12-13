# Chassis

Open-source building blocks for the business applications I build for small companies, on top of [HardSlice](https://github.com/vincentaugerot/hardslice) (.NET) and Angular.

**Status: first preview in preparation.** The .NET and Angular libraries below are extracted from a real application, built, tested and packed by the CI of this repository. They are not on NuGet or npm yet: the first public version will be `0.1.0-preview.1`. Every version stays `0.x`, and its API may change, until the packages are stable. What each version holds is in [CHANGELOG.md](CHANGELOG.md), how it is released in [docs/releasing.md](docs/releasing.md).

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

| Package | What it does |
|---|---|
| `@vincentaugerot/chassis-auth` | The session that the API keeps in a cookie: read before the first page, guards of the pages, a 401 sent to the sign-in and back, the endpoints of the sign-in, the invitations and the passwords. A limit of the API never signs anyone out. Helpers for the tests in `/testing`. |
| `@vincentaugerot/chassis-monitoring` | Sentry started from the settings that the API writes in the page: errors, traces of the navigations, the identifier of the member and no other personal data. |
| `@vincentaugerot/chassis-export` | The link that downloads the CSV export of a list with its current filters. |
| `@vincentaugerot/chassis-files` | Photos reduced and compressed in the browser, without their metadata, sent with new attempts when the network fails, and shown as a thumbnail that opens the photo. |

Angular 22, built in the Angular Package Format, with Angular, RxJS and Sentry as peer dependencies. Each one has a short README with an example in [`npm/projects/`](npm/projects/); the workspace is described in [`npm/README.md`](npm/README.md).

## Principles

- **Runtime only.** An application built on Chassis builds, runs and deploys with public packages alone. No private tool is ever needed to keep it alive.
- **One repository, one version.** The .NET and Angular packages are released together, under the version of one git tag, so a fix lands on both sides at once.
- **MIT licence.** Whoever owns an application owns everything it runs on. Every dependency, direct and transitive, is under a permissive licence, checked by the CI on the version used (`tools/check-licenses.mjs`).

## Build

```bash
dotnet build Chassis.slnx
dotnet test --solution Chassis.slnx       # the tests of Chassis.Files.S3 need Docker
dotnet pack Chassis.slnx -c Release -o artifacts/

cd npm
npm ci
npm run lint && npm test && npm run build
npm run pack                              # npm/artifacts/*.tgz
cd ..

node tools/check-versions.mjs             # both sides carry one version
node tools/check-licenses.mjs             # every dependency under an allowed licence, after restore and npm ci
```

The version is that of the last git tag `v*`, computed by MinVer (`0.1.0-preview.0.<commits>` before the first one): the npm build asks the .NET SDK for it.

## Security

To report a vulnerability, see [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)
