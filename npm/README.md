# The npm packages of Chassis

An Angular CLI workspace without an application: each project of `projects/` is a library, built by `@angular/build:library` into the Angular Package Format and published as `@vincentaugerot/<project>`.

```bash
npm ci
npm run lint    # tools/check-manifests.mjs, then ESLint and its boundaries
npm test        # Vitest, through ng test
npm run build   # each library into dist/, partial compilation, with the version of the repository
npm run pack    # each built library into artifacts/*.tgz, as npm publish would send it
```

## Rules

- A library imports only the other libraries of Chassis and the packages that its `package.json` declares in `peerDependencies`; it has no `dependencies`. `tools/check-manifests.mjs` checks it, with the name, the licence, the public access and the repository of each `package.json`.
- Every library has the one version of the repository, which comes from the last git tag `v*` (`../docs/releasing.md`). Its `package.json` holds the placeholder `0.0.0-dev`, for its version and for the libraries of Chassis it depends on: `npm run build` asks MinVer for the version through the .NET SDK (`tools/version.mjs`) and writes it in `dist/`, so the build needs the .NET SDK of `../global.json`.
- A peer dependency names the major version that the library needs (`^22.0.0` for Angular); the tests run on the versions of `package-lock.json`.
- Every package of `package-lock.json` is under an allowed licence, read in its `package.json` at the version of the lock: `node ../tools/check-licenses.mjs npm`, run by the CI after `npm ci`. What the libraries bring to an application (their peers and everything those depend on) takes a permissive licence only; the tools of the workspace may also take one of the named exceptions below.

## Dependencies and their licences

The published packages depend only on their peers:

| Package | Range | Licence |
|---|---|---|
| `@angular/common`, `@angular/core`, `@angular/router` | `^22.0.0` | MIT |
| `rxjs` | `^7.4.0`, the range of Angular 22 | Apache-2.0 |
| `@sentry/angular` | `^11.0.0` | MIT |

The tools of the workspace, never published (versions of `package-lock.json`):

| Package | Version | Licence |
|---|---|---|
| `@angular/build`, `@angular/cli` | 22.3.0 | MIT |
| `@angular/compiler`, `@angular/compiler-cli`, `@angular/platform-browser` | 22.3.2 | MIT |
| `@eslint/js` | 10.0.1 | MIT |
| `angular-eslint` | 22.8.0 | MIT |
| `eslint` | 10.16.0 | MIT |
| `eslint-import-resolver-typescript` | 4.4.6 | ISC |
| `eslint-plugin-boundaries` | 7.4.5 | MIT |
| `jsdom` | 31.0.1 | MIT |
| `tslib` | 2.9.1 | 0BSD |
| `typescript` | 6.0.3 | Apache-2.0 |
| `typescript-eslint` | 8.74.0 | MIT |
| `vitest` | 5.1.2 | MIT |

Among what they bring, `lightningcss` (MPL-2.0) and the data of `caniuse-lite` (CC-BY-4.0), both through `@angular/build`, are used by the build only and never end up in a package: they are the two exceptions of `../tools/check-licenses.mjs`, accepted for the tools only.
