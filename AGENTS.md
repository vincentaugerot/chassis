# AGENTS.md

Chassis holds the runtime libraries shared by the business applications built on HardSlice and Angular: public, MIT, one repository, one version for every package.

## Map

| Path | Contains |
|---|---|
| `src/Chassis.*/` | One NuGet package each, `VincentAugerot.Chassis.*`, namespaces and assemblies `Chassis.*`, with its `README.md` (packed). |
| `tests/Chassis.Tests/` | The tests of every package, one folder per package; `Repository/` checks what the projects of `src/` reference. The tests of `Chassis.Files.S3` need Docker. |
| `npm/` | The Angular CLI workspace of the npm packages, libraries only (`npm/README.md`): `projects/chassis-*/`, one package `@vincentaugerot/chassis-*` each, with its `README.md` (packed) and its specs (Vitest); `tools/` checks the `package.json` and the imports of each library, builds them in order with the version of MinVer (`tools/version.mjs`) and packs them into `npm/artifacts/`. |
| `Directory.Build.props` | Build settings and the common NuGet metadata. `src/Directory.Build.props` makes each project of `src/` a package, and sets MinVer, which reads the one version of every package, .NET and npm, from the last git tag `v*` (`docs/releasing.md`). |
| `Directory.Packages.props` | Every package version, its licence written beside it. |
| `.github/workflows/dotnet.yml` | Build, tests and pack of the .NET packages on every push and pull request. Publishes nothing. |
| `.github/workflows/npm.yml` | Lint, tests, build and pack of the npm packages on every push and pull request. Publishes nothing. |
| `.github/workflows/release.yml` | The release, from a tag `v*`: calls both workflows above, checks one version, publishes on npm and on NuGet (off while `vars.NUGET_PUBLISH` is not `true`) by trusted publishing, creates the GitHub release. Run by hand, a dry run. |
| `tools/` | `check-versions.mjs`: every package packed carries one version; `release-notes.mjs`: the section of a version in `CHANGELOG.md`. Node, no dependency. |
| `docs/releasing.md` | The setup of npm and NuGet, done once, how to release a preview and what to do when a step fails. |
| `docs/decisions.md` | The decisions taken while building the repository, dated (in French). |
| `CHANGELOG.md` | What changes, one section per version, under `Unreleased` until a release. |

## Rules

- A package never references an application: only NuGet packages and the other packages of `src/` (`tests/Chassis.Tests/Repository/`). An npm library imports only the other libraries of Chassis and the peer dependencies that its `package.json` declares (`npm run lint`).
- A dependency is under a free and permissive licence, checked on the version used, and written beside its version in `Directory.Packages.props`, or in the tables of `npm/README.md` for npm. PDFsharp and MigraDoc stay pinned to exactly 6.2.4: later versions are under AGPL.
- No em dash anywhere, in code, comments or docs.
- Code, names, READMEs and docs in English; `docs/decisions.md` in French. No name of a client or of a source application in the code or the READMEs.
- A change to a package adds its line to `CHANGELOG.md` under `## Unreleased`, in the same commit.
- The version is written nowhere: it comes from the git tag through MinVer, and the `package.json` of the npm libraries hold the placeholder `0.0.0-dev`, replaced in `dist/` by the build. Never write a version by hand.
- Nothing is published from a task: no `dotnet nuget push`, no `npm publish`, no tag created or pushed. Releasing is the person's, by `docs/releasing.md`.
- Before finishing: `dotnet build Chassis.slnx` and `dotnet test --solution Chassis.slnx` without a new warning, and `dotnet pack Chassis.slnx -c Release -o artifacts/` when a package changes. In `npm/`: `npm run lint`, `npm test` and `npm run build`, and `npm run pack` when a library changes. When both sides were packed: `node tools/check-versions.mjs`, after emptying `artifacts/` and `npm/artifacts/` of older packs.
