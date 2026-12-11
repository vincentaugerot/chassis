// Checks that the .NET and the npm packages built from one commit carry one version: a .nupkg and its .snupkg for each project of
// src/, a .tgz for each library of npm/projects/, every one at the same version, and the libraries of Chassis that an npm package
// depends on at that version too. Given a version, they must carry that one: the release checks the version of its tag.
//
//   node tools/check-versions.mjs [--nuget artifacts] [--npm npm/artifacts] [--expected 0.1.0-preview.2]
//
// Run after dotnet pack -o artifacts/ and npm run pack. On GitHub Actions, the version and whether it is a preview are also written
// to the outputs of the step.
import { execFileSync } from 'node:child_process';
import { appendFileSync, existsSync, readdirSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const { values: options } = parseArgs({
  options: {
    nuget: { type: 'string', default: path.join(repository, 'artifacts') },
    npm: { type: 'string', default: path.join(repository, 'npm', 'artifacts') },
    expected: { type: 'string' },
  },
});

const errors = [];
const versions = new Map(); // version -> the packages that carry it

const carry = (version, what) => versions.set(version, [...(versions.get(version) ?? []), what]);
const directories = (folder) =>
  readdirSync(folder, { withFileTypes: true })
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name);
const files = (folder, extension) =>
  existsSync(folder) ? readdirSync(folder).filter((file) => file.endsWith(extension)) : [];

// NuGet: the file name of a package is its identifier, a dot and its version, which starts with a digit.
const nupkgs = files(options.nuget, '.nupkg');
const snupkgs = files(options.nuget, '.snupkg');
const projects = directories(path.join(repository, 'src')).filter((project) =>
  existsSync(path.join(repository, 'src', project, `${project}.csproj`)),
);
for (const project of projects) {
  const id = `VincentAugerot.${project}`;
  const own = nupkgs.filter((file) => file.startsWith(`${id}.`) && /^\d/.test(file.slice(id.length + 1)));
  if (own.length !== 1) {
    errors.push(`${id}: ${own.length} .nupkg in ${options.nuget}, expected 1${own.length > 1 ? ' (empty the folder, then pack again)' : ''}.`);
    continue;
  }
  const version = own[0].slice(id.length + 1, -'.nupkg'.length);
  carry(version, id);
  if (!snupkgs.includes(`${id}.${version}.snupkg`)) errors.push(`${id}: no ${id}.${version}.snupkg beside its .nupkg.`);
}

// npm: the package.json in each tarball, its name, its version and those of the libraries of Chassis it depends on.
const scope = '@vincentaugerot/';
const manifests = files(options.npm, '.tgz').map((file) =>
  JSON.parse(execFileSync('tar', ['-xzOf', path.join(options.npm, file), 'package/package.json'], { encoding: 'utf8' })),
);
for (const library of directories(path.join(repository, 'npm', 'projects'))) {
  const name = scope + library;
  const own = manifests.filter((manifest) => manifest.name === name);
  if (own.length !== 1) {
    errors.push(`${name}: ${own.length} .tgz in ${options.npm}, expected 1${own.length > 1 ? ' (empty the folder, then pack again)' : ''}.`);
    continue;
  }
  const [manifest] = own;
  carry(manifest.version, name);
  for (const [peer, range] of Object.entries(manifest.peerDependencies ?? {})) {
    if (peer.startsWith(scope) && range !== manifest.version) errors.push(`${name}: depends on ${peer} ${range}, not ${manifest.version}.`);
  }
}

if (versions.size > 1) {
  errors.push(`More than one version: ${[...versions].map(([version, packages]) => `${version} (${packages.join(', ')})`).join('; ')}.`);
}
const [version] = versions.keys();
if (options.expected && versions.size === 1 && version !== options.expected) {
  errors.push(`The packages carry ${version}, expected ${options.expected}.`);
}

if (errors.length > 0) {
  console.error(errors.join('\n'));
  process.exit(1);
}
console.log(`${projects.length} NuGet packages with their symbols and ${manifests.length} npm packages, all at version ${version}.`);
// A version with a suffix, 0.1.0-preview.2, is a preview.
if (process.env.GITHUB_OUTPUT) appendFileSync(process.env.GITHUB_OUTPUT, `version=${version}\nprerelease=${version.includes('-')}\n`);
