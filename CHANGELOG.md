# Changelog

All the packages of this repository share one version. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

A change to a package adds its line under `Unreleased`. A release moves those lines under `## <version> - <date>`, whose section becomes the notes of its GitHub release ([docs/releasing.md](docs/releasing.md)).

## Unreleased

### Added

- The eight .NET packages `VincentAugerot.Chassis.Csv`, `.Email`, `.Email.Resend`, `.Files`, `.Files.S3`, `.Images`, `.Pdf` and `.Qr`, extracted from a real application at its commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f`, with their tests. Not published.
- A test that keeps every project of `src/` free of references other than NuGet packages and the other packages of Chassis.
- The CI workflow `.github/workflows/dotnet.yml`: build, tests and pack on every push and pull request, the packages kept as artifacts.
- The four npm packages `@vincentaugerot/chassis-auth` (with its entry point `/testing`), `chassis-monitoring`, `chassis-export` and `chassis-files`, extracted from a real application at its commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f`, with their 41 tests, in an Angular 22 workspace under `npm/`. Not published.
- `npm/tools/check-manifests.mjs`, run by `npm run lint`: each library has a public MIT `package.json` and imports only the other libraries of Chassis and its peer dependencies.
- The CI workflow `.github/workflows/npm.yml`: lint, tests, build and `npm pack` on every push and pull request, the packages kept as artifacts.
- One version for every package, .NET and npm, read from the git tag `v*` by MinVer 8.0.0 (Apache-2.0, a tool of the build only) and written by the build in the `package.json` of each npm package; `tools/check-versions.mjs` checks that both sides carry it. Before any tag, `0.1.0-preview.0.<commits>`. The source application, read at its commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f`, keeps its copies of the packages until they are published.
- The release workflow `.github/workflows/release.yml`, started by a tag `v*`: build, tests and pack of both sides, one version checked, npm by trusted publishing with provenance, NuGet by trusted publishing once the repository variable `NUGET_PUBLISH` is `true` (off until then, the packages kept as artifacts), and a GitHub release with the notes of `CHANGELOG.md` (`tools/release-notes.mjs`) and every package attached. Run by hand, a dry run that publishes nothing. Nothing released yet.
- `docs/releasing.md`: the setup of npm and NuGet, done once, and how to release a preview.
- `tools/check-licenses.mjs`, run by both CI workflows: the licence of every dependency, direct and transitive, read on the version used (the `.nuspec` restored, the `package.json` of the version of `npm/package-lock.json`), against an allowed list of permissive licences; it fails naming the package, its version and its licence. Today 57 NuGet and 606 npm packages pass; PDFsharp and PDFsharp-MigraDoc 6.5.0 (AGPL-3.0-only) fail it.
- `.github/dependabot.yml`: weekly updates of NuGet, npm and the GitHub Actions, one grouped pull request per ecosystem, without major versions, PDFsharp and MigraDoc ignored from 6.3.
- `SECURITY.md`: how to report a vulnerability privately, and the versions supported, the latest preview.
