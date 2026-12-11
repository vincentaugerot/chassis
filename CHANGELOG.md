# Changelog

All the packages of this repository share one version. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/).

## Unreleased

### Added

- The eight .NET packages `VincentAugerot.Chassis.Csv`, `.Email`, `.Email.Resend`, `.Files`, `.Files.S3`, `.Images`, `.Pdf` and `.Qr`, extracted from a real application at its commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f`, with their tests. Version `0.1.0-preview.1`, not published.
- A test that keeps every project of `src/` free of references other than NuGet packages and the other packages of Chassis.
- The CI workflow `.github/workflows/dotnet.yml`: build, tests and pack on every push and pull request, the packages kept as artifacts.
- The four npm packages `@vincentaugerot/chassis-auth` (with its entry point `/testing`), `chassis-monitoring`, `chassis-export` and `chassis-files`, extracted from a real application at its commit `7e65c836c98b9441b3fad5f3a8220f3492cabb5f`, with their 41 tests, in an Angular 22 workspace under `npm/`. Version `0.1.0-preview.1`, not published.
- `npm/tools/check-manifests.mjs`, run by `npm run lint`: each library has the version of `Directory.Build.props`, a public MIT `package.json`, and imports only the other libraries of Chassis and its peer dependencies.
- The CI workflow `.github/workflows/npm.yml`: lint, tests, build and `npm pack` on every push and pull request, the packages kept as artifacts.
