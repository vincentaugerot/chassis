# AGENTS.md

Chassis holds the runtime libraries shared by the business applications built on HardSlice and Angular: public, MIT, one repository, one version for every package.

## Map

| Path | Contains |
|---|---|
| `src/Chassis.*/` | One NuGet package each, `VincentAugerot.Chassis.*`, namespaces and assemblies `Chassis.*`, with its `README.md` (packed). |
| `tests/Chassis.Tests/` | The tests of every package, one folder per package; `Repository/` checks what the projects of `src/` reference. The tests of `Chassis.Files.S3` need Docker. |
| `Directory.Build.props` | Build settings and the common NuGet metadata, the one version included. `src/Directory.Build.props` makes each project of `src/` a package. |
| `Directory.Packages.props` | Every package version, its licence written beside it. |
| `.github/workflows/dotnet.yml` | Build, tests and pack on every push and pull request. Publishes nothing. |
| `docs/decisions.md` | The decisions taken while building the repository, dated (in French). |
| `CHANGELOG.md` | What changes, under `Unreleased` until a release. |

## Rules

- A package never references an application: only NuGet packages and the other packages of `src/` (`tests/Chassis.Tests/Repository/`).
- A dependency is under a free and permissive licence, checked on the version used, and written beside its version in `Directory.Packages.props`. PDFsharp and MigraDoc stay pinned to exactly 6.2.4: later versions are under AGPL.
- No em dash anywhere, in code, comments or docs.
- Code, names, READMEs and docs in English; `docs/decisions.md` in French. No name of a client or of a source application in the code or the READMEs.
- Nothing is published from a task: no `dotnet nuget push`, no `npm publish`, no tag pushed.
- Before finishing: `dotnet build Chassis.slnx` and `dotnet test --solution Chassis.slnx` without a new warning, and `dotnet pack Chassis.slnx -c Release -o artifacts/` when a package changes.
