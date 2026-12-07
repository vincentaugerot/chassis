# Chassis

Open-source building blocks for the business applications I build for small companies, on top of [HardSlice](https://github.com/vincentaugerot/hardslice) (.NET) and Angular.

**Status: in preparation.** The first libraries are being extracted from a real application. Nothing is published yet.

## What it will hold

| Side | Packages | Examples |
|---|---|---|
| .NET | NuGet `Chassis.*` | E-mails, file storage, PDF documents |
| Angular | npm `@vincentaugerot/chassis-*` | Design system, authentication, generated API client |

## Principles

- **Runtime only.** An application built on Chassis builds, runs and deploys with public packages alone. No private tool is ever needed to keep it alive.
- **One repository, one version.** The .NET and Angular packages are released together, so a fix lands on both sides at once.
- **MIT licence.** Whoever owns an application owns everything it runs on.

## License

[MIT](LICENSE)
