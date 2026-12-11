# Releasing

Every package of the repository, the NuGet packages `VincentAugerot.Chassis.*` and the npm packages `@vincentaugerot/chassis-*`, is released together under one version. A git tag `v<version>` on `main` releases it: `.github/workflows/release.yml` builds, tests and packs both sides, checks that they carry the version of the tag, publishes them by trusted publishing (no token stored anywhere) and creates the GitHub release.

## The version

The version is written nowhere in the sources: it comes from the last tag `v*`.

- **.NET.** [MinVer](https://github.com/adamralph/minver) computes it at each build (`src/Directory.Build.props`). On the commit of the tag `v0.1.0-preview.2`, it is `0.1.0-preview.2`. On a later commit, it is `0.1.0-preview.2.3`, three commits after the tag. Before any tag, it is `0.1.0-preview.0.<commits>`.
- **npm.** The `package.json` of each library holds the placeholder `0.0.0-dev`. `npm run build` asks MinVer for the version, through the .NET SDK (`npm/tools/version.mjs`), and writes it in the `package.json` of each library in `npm/dist/`, with the exact version of the libraries of Chassis it depends on.
- **The check.** `node tools/check-versions.mjs` reads every package in `artifacts/` and `npm/artifacts/`: a `.nupkg` and a `.snupkg` for each project of `src/`, a `.tgz` for each library of `npm/projects/`, every one at the same version. The release also requires the version of its tag (`--expected`).

Previews are `0.1.0-preview.N`, then `0.2.0-preview.N` and so on: everything stays `0.x` until the packages are stable. A version with a suffix is published on npm under the dist-tag `next` (install it with `@next` or its exact version) and as a prerelease on NuGet and GitHub.

To see the version of the current commit, and check both sides by hand:

```bash
node npm/tools/version.mjs
rm -rf artifacts npm/artifacts
dotnet pack Chassis.slnx -c Release -o artifacts/
(cd npm && npm run build && npm run pack)
node tools/check-versions.mjs
```

## The changelog

`CHANGELOG.md` has one section per version. A change to a package adds its line under `## Unreleased`, in the same commit. Releasing a version moves those lines under `## <version> - <date>`. The release workflow publishes nothing when the section of its version is missing or empty: those lines are the notes of the GitHub release (`tools/release-notes.mjs`).

## Setting up, once

### GitHub

Nothing to set for npm: the workflow asks GitHub for an OIDC token itself (`id-token: write`). For NuGet, two repository variables, written later (see [NuGet](#nuget)): Settings, Secrets and variables, Actions, Variables.

Optionally, a tag ruleset (Settings, Rules, Rulesets, New tag ruleset, target `v*`, restrict creations, updates and deletions) keeps anyone else from pushing a release tag.

For security (Settings, Advanced Security, or Code security on older settings pages):

- **Private vulnerability reporting**: on. `SECURITY.md` sends reporters to it.
- **Dependabot alerts** and **Dependabot security updates**: on. The weekly version updates of `.github/dependabot.yml` need nothing more.

### npm

1. **The account and its scope.** Sign up on [npmjs.com](https://www.npmjs.com/) with the username `vincentaugerot`: the scope `@vincentaugerot` is that of the user, nothing to create. Turn on two-factor authentication (Account, Two-Factor Authentication).
2. **The first version of each package, by hand.** npm links a trusted publisher to a package that already exists only. The first release (see [Releasing a preview](#releasing-a-preview)) therefore stops at the job `npm-publish`, which fails on the first package. Nothing has been published yet at that point. Then:
   1. Download the artifact `npm-packages` of that run (the page of the run, Artifacts) and unzip it.
   2. Publish each tarball by hand, in that folder, with a code of your two-factor authentication. The `./` matters: without it, npm reads the path as a repository on GitHub.

      ```bash
      npm login
      for tarball in ./vincentaugerot-chassis-*.tgz; do npm publish "$tarball" --access public --tag next; done
      ```

   3. On the page of the run, Re-run failed jobs: `npm-publish` skips the versions now on npm, and `github-release` creates the release.

   This first version has no provenance; the next ones will.
3. **A trusted publisher for each package**, `chassis-auth`, `chassis-monitoring`, `chassis-export` and `chassis-files`. Do it shortly before the next release: a trusted publisher that has not published within 2 days expires, and must then be deleted and added again. On npmjs.com, the package, Settings, Trusted Publisher, GitHub Actions:
   - Organization or user: `vincentaugerot`
   - Repository: `chassis`
   - Workflow filename: `release.yml`
   - Environment name: empty
   - Allowed actions: check `npm publish`. A trusted publisher created now allows only `npm stage publish` by default, and the workflow runs `npm publish`.

   A trusted publisher cannot be edited: to change it, delete it and add it again. Renaming `release.yml` breaks every one of them.
4. **Tokens off.** Once the next release has gone through the trusted publishers, on each package: Settings, Publishing access, "Require two-factor authentication and disallow tokens". Only `release.yml` publishes from then on.

A package added to `npm/projects/` later goes through steps 2 to 4 again for its first version.

### NuGet

Until this is done, the release builds and keeps the NuGet packages but never pushes them: the summary of the run says so, and the `.nupkg` and `.snupkg` stay in the artifact `nuget-packages` of the run and in the attachments of the GitHub release.

1. **The account.** Sign in on [nuget.org](https://www.nuget.org/) and note its username, the one in the address of its profile: `NuGet/login` asks for it, never the e-mail address.
2. **The prefix, optional.** Ask nuget.org to reserve the prefix `VincentAugerot.` ([ID prefix reservation](https://learn.microsoft.com/en-us/nuget/nuget-org/id-prefix-reservation), by e-mail to `account@nuget.org`): nobody else can then publish a package named `VincentAugerot.*`, and nuget.org shows the packages as verified.
3. **The trusted publishing policy.** Your username, Trusted Publishing, add a policy:
   - Policy owner: your account
   - Repository Owner: `vincentaugerot`
   - Repository: `chassis`
   - Workflow File: `release.yml`, the file name only
   - Environment: empty
   - Packages: `VincentAugerot.Chassis.*`, with the scope that allows new packages as well as new versions: the first release creates the eight packages.

   A policy may start "temporarily active" for 7 days: publish within that time, or it turns inactive and must be activated again. Once it has published, it stays active.
4. **The repository variables**, on GitHub (Settings, Secrets and variables, Actions, Variables):
   - `NUGET_USER`: the username of step 1;
   - `NUGET_PUBLISH`: `true`. Any other value, or none, turns the push off.
5. **The versions already released.** For a tag released while NuGet was off: Actions, Release, Run workflow, "Use workflow from" the tag, dry-run unchecked. The run builds the tag again, skips the npm versions already published, pushes the NuGet packages and updates the GitHub release.

## Releasing a preview

1. **`main` is ready.** Its CI is green, and `CHANGELOG.md` has the lines of the release under `## Unreleased`.
2. **A dry run, optional.** Actions, Release, Run workflow, on `main`, dry-run checked (the default). It builds and tests both sides, checks the versions and the notes of `Unreleased`, runs `npm publish --dry-run` for each package and shows the `dotnet nuget push` it would run, without running it. It publishes nothing and creates no release. Its version is that of the commit, `0.1.0-preview.1.4` for instance, not that of the tag to come. A dry run works on any branch.
3. **The changelog.** Move the lines of `## Unreleased` under a new section `## 0.1.0-preview.2 - 2026-12-20`, below an empty `## Unreleased`. Commit it on `main` (`chore: release 0.1.0-preview.2`) and push.
4. **The tag**, on that commit of `main`, then pushed:

   ```bash
   git switch main && git pull
   git tag -a v0.1.0-preview.2 -m "0.1.0-preview.2"
   git push origin v0.1.0-preview.2
   ```

5. **The run.** Actions, Release. Its summary gives the version, the notes, what npm published, whether NuGet pushed or why not, and the address of the GitHub release.
6. **Checks.**
   - `npm view @vincentaugerot/chassis-auth@next version` gives the version, and the page of each package on npmjs.com shows its provenance.
   - With NuGet on, `dotnet package search VincentAugerot.Chassis --prerelease` (or the profile on nuget.org) lists the eight packages. nuget.org indexes a package within a few minutes.
   - The GitHub release has the notes and 20 files: 8 `.nupkg`, 8 `.snupkg` and 4 `.tgz`.

## When a step fails

A version published on npm or NuGet is never published again under the same number, nor replaced: npm refuses a version that has ever existed, even after an unpublish, and NuGet can only unlist a package. The tag of a version that has been published, even in part, is never moved nor deleted.

- **Before anything is published** (the jobs `dotnet`, `npm` or `check` failed: a test, two versions, notes missing in `CHANGELOG.md`). Fix it on `main`, then move the tag to the fixed commit: `git tag -d v0.1.0-preview.2 && git push origin :refs/tags/v0.1.0-preview.2`, then tag and push again. Allowed only because nothing went out.
- **`npm-publish` or `nuget-publish` failed** (a trusted publisher missing or expired, a policy inactive, a network error). Some packages may be published already. Fix the cause, then Re-run failed jobs on the page of the run: a version already on npm is skipped, and `dotnet nuget push --skip-duplicate` skips a version already on NuGet. The GitHub release waits for both jobs.
- **`github-release` failed.** Re-run it: it creates the release, or updates its notes and files when it exists.
- **A package published is wrong.** Release the next version, `0.1.0-preview.3`, with the fix. Then mark the bad one: `npm deprecate @vincentaugerot/chassis-auth@0.1.0-preview.2 "Use 0.1.0-preview.3"` for each npm package, and on nuget.org, Manage package, deprecate or unlist the version.

## A vulnerability

A report arrives privately, as a draft security advisory (`SECURITY.md`). Fix it in the private fork that the advisory offers, or on `main` when the fix reveals nothing, and release the next preview as above. Then, on the advisory: the affected versions (those below the fixed one), the patched version, then Publish advisory. GitHub then alerts the applications that use an affected version.
