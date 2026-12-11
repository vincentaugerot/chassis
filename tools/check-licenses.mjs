// Checks the licence of every dependency, direct and transitive, on the version used: for NuGet, the .nuspec of the version that
// dotnet restore resolved (obj/project.assets.json of each project of Chassis.slnx); for npm, the package.json of the version that
// npm/package-lock.json pins. Each licence is an SPDX expression that must be satisfied by the licences of `allowed` alone. It fails
// naming the package, its version and its licence.
//
//   node tools/check-licenses.mjs [dotnet] [npm]     both sides when none is named
//
// Run after dotnet restore for dotnet, after npm ci in npm/ for npm. What the packages of Chassis bring to an application (the
// packages of the projects of src/; the peer dependencies of the npm libraries, with everything they depend on) takes `allowed`
// only. What only builds and tests the repository may also take one of `toolExceptions`, each with its reason.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');

// Free and permissive licences, without copyleft (SPDX identifiers). A licence added here is read first.
const allowed = new Set([
  'MIT',
  'MIT-0',
  'Apache-2.0',
  'BSD-2-Clause',
  'BSD-3-Clause',
  'ISC',
  '0BSD',
  'BlueOak-1.0.0',
  'Zlib',
  'BSL-1.0',
  'Unlicense',
  'CC0-1.0',
]);
const allowedIds = new Set([...allowed].map((id) => id.toLowerCase())); // SPDX identifiers are compared ignoring case.

// Licences accepted for the tools of the repository only, never for what a package of Chassis brings. A package matches by its name
// and its exact licence: if its licence changes, the check fails again.
const toolExceptions = [
  {
    side: 'npm',
    name: /^lightningcss(-.+)?$/,
    licence: 'MPL-2.0',
    reason: 'the CSS compiler of @angular/build, used by the build only, never in a package; MPL-2.0 binds its own files only.',
  },
  {
    side: 'npm',
    name: /^caniuse-lite$/,
    licence: 'CC-BY-4.0',
    reason: 'the browser data of @angular/build and its browserslist, used by the build only; attribution, no copyleft.',
  },
];

const { positionals } = parseArgs({ allowPositionals: true });
const sides = positionals.length > 0 ? positionals : ['dotnet', 'npm'];
for (const side of sides) {
  if (side !== 'dotnet' && side !== 'npm') {
    console.error(`Unknown side ${side}: dotnet or npm.`);
    process.exit(2);
  }
}

const errors = [];
const summaries = [];

// An SPDX expression, satisfied when `accepts` holds for one side of each OR and both sides of each AND. A licence WITH an exception
// is that licence, the exception only adding permissions. Anything else, such as "SEE LICENSE IN" or UNLICENSED, is not satisfied.
function satisfies(expression, accepts) {
  const tokens = expression.match(/\(|\)|[^\s()]+/g) ?? [];
  let position = 0;
  const peek = () => tokens[position]?.toUpperCase();
  const fail = () => {
    throw new Error(`not an SPDX expression: ${expression}`);
  };
  const primary = () => {
    const token = tokens[position++];
    if (token === undefined || token === ')') fail();
    let result;
    if (token === '(') {
      result = or();
      if (tokens[position++] !== ')') fail();
    } else {
      if (['AND', 'OR', 'WITH'].includes(token.toUpperCase())) fail();
      result = accepts(token.replace(/\+$/, ''));
    }
    if (peek() === 'WITH') {
      position += 1;
      if (tokens[position++] === undefined) fail();
    }
    return result;
  };
  const and = () => {
    let result = primary();
    while (peek() === 'AND') {
      position += 1;
      result = primary() && result;
    }
    return result;
  };
  const or = () => {
    let result = and();
    while (peek() === 'OR') {
      position += 1;
      result = and() || result;
    }
    return result;
  };
  try {
    const result = or();
    return position === tokens.length && result;
  } catch {
    return false;
  }
}

// Checks one package: its licence is allowed, or, for a tool only, one of the exceptions of its side.
function check(side, name, version, licence, shipped, where) {
  if (licence && satisfies(licence, (id) => allowedIds.has(id.toLowerCase()))) return;
  const exception = toolExceptions.find((e) => e.side === side && e.name.test(name) && e.licence === licence);
  if (exception && !shipped) return;
  const why = !licence
    ? 'no licence declared'
    : exception
      ? `${licence}, accepted for the tools only, but a package of Chassis brings it`
      : `${licence}, not an allowed licence`;
  errors.push(`${side}: ${name} ${version}: ${why} (${where}).`);
}

// NuGet: every package that restore resolved for each project of the solution, its licence in the .nuspec of that version.
function checkDotnet() {
  const solution = readFileSync(path.join(repository, 'Chassis.slnx'), 'utf8');
  const projects = [...solution.matchAll(/<Project\s+Path="([^"]+)"/g)].map((match) => match[1].replaceAll('\\', '/'));
  const packages = new Map(); // id/version -> { nuspec, shipped, projects }
  for (const project of projects) {
    const assetsFile = path.join(repository, path.dirname(project), 'obj', 'project.assets.json');
    if (!existsSync(assetsFile)) {
      errors.push(`dotnet: no ${path.relative(repository, assetsFile)}: run dotnet restore Chassis.slnx first.`);
      continue;
    }
    const assets = JSON.parse(readFileSync(assetsFile, 'utf8'));
    const folders = Object.keys(assets.packageFolders ?? {});
    const name = path.basename(project, '.csproj');
    for (const [key, library] of Object.entries(assets.libraries)) {
      if (library.type !== 'package') continue;
      const nuspecFile = library.files.find((file) => file.endsWith('.nuspec'));
      const folder = folders.find((candidate) => existsSync(path.join(candidate, library.path, nuspecFile ?? '')));
      const entry = packages.get(key) ?? { nuspec: folder && nuspecFile && path.join(folder, library.path, nuspecFile), shipped: false, projects: [] };
      entry.shipped ||= project.startsWith('src/');
      entry.projects.push(name);
      packages.set(key, entry);
    }
  }
  let shipped = 0;
  for (const [key, entry] of [...packages].sort(([a], [b]) => a.localeCompare(b))) {
    const [id, version] = key.split('/');
    const where = `used by ${entry.projects.join(', ')}`;
    if (entry.shipped) shipped += 1;
    if (!entry.nuspec) {
      errors.push(`dotnet: ${id} ${version}: no .nuspec in the packages folder: run dotnet restore Chassis.slnx first (${where}).`);
      continue;
    }
    const nuspec = readFileSync(entry.nuspec, 'utf8');
    const expression = nuspec.match(/<license\s+type="expression"\s*>([^<]+)<\/license>/)?.[1].trim();
    // A licence in a file or behind a URL is not read by a machine: it fails, to be read by a person and the package replaced.
    const file = nuspec.match(/<license\s+type="file"\s*>([^<]+)<\/license>/)?.[1].trim();
    const url = nuspec.match(/<licenseUrl>([^<]+)<\/licenseUrl>/)?.[1].trim();
    const licence = expression ?? (file ? `the file ${file}` : url ? `the page ${url}` : undefined);
    check('dotnet', id, version, licence, entry.shipped, where);
  }
  summaries.push(`NuGet: ${packages.size} packages, ${shipped} brought by the packages of Chassis and ${packages.size - shipped} for the tests and the build only.`);
}

// npm: every package of npm/package-lock.json, its licence in its package.json as installed by npm ci, or, for a package of another
// platform that npm ci did not install, as the lock file copied it from the package.json of that version.
function checkNpm() {
  const workspace = path.join(repository, 'npm');
  const lock = JSON.parse(readFileSync(path.join(workspace, 'package-lock.json'), 'utf8'));
  const entries = lock.packages;

  // Where Node finds the package `name` from the package at `from`: its own node_modules, then those of each folder above it.
  const resolve = (from, name) => {
    for (let base = from; ; ) {
      const candidate = `${base ? `${base}/` : ''}node_modules/${name}`;
      if (entries[candidate]) return candidate;
      if (!base) return undefined;
      const index = base.lastIndexOf('/node_modules/');
      base = index < 0 ? '' : base.slice(0, index);
    }
  };

  // What the libraries bring to an application: their peer dependencies and everything those depend on, at the versions of the lock.
  const shipped = new Set();
  const queue = [];
  for (const library of readdirSync(path.join(workspace, 'projects'))) {
    const manifest = JSON.parse(readFileSync(path.join(workspace, 'projects', library, 'package.json'), 'utf8'));
    for (const name of Object.keys(manifest.peerDependencies ?? {})) {
      if (!name.startsWith('@vincentaugerot/')) queue.push(resolve('', name));
    }
  }
  while (queue.length > 0) {
    const key = queue.pop();
    if (!key || shipped.has(key)) continue;
    shipped.add(key);
    const entry = entries[key];
    for (const name of Object.keys({ ...entry.dependencies, ...entry.optionalDependencies, ...entry.peerDependencies })) {
      queue.push(resolve(key, name));
    }
  }

  let count = 0;
  let notInstalled = 0;
  for (const [key, entry] of Object.entries(entries)) {
    if (key === '' || entry.link) continue;
    count += 1;
    const name = entry.name ?? key.slice(key.lastIndexOf('node_modules/') + 'node_modules/'.length);
    const manifestFile = path.join(workspace, key, 'package.json');
    let licence = entry.license;
    if (existsSync(manifestFile)) {
      const manifest = JSON.parse(readFileSync(manifestFile, 'utf8'));
      if (manifest.version !== entry.version) {
        errors.push(`npm: ${name}: ${manifest.version} installed, ${entry.version} in package-lock.json: run npm ci first.`);
        continue;
      }
      licence = npmLicence(manifest);
    } else if (!entry.optional) {
      errors.push(`npm: ${name} ${entry.version}: not installed: run npm ci in npm/ first.`);
      continue;
    } else {
      notInstalled += 1;
    }
    const isShipped = shipped.has(key);
    check('npm', name, entry.version, licence, isShipped, isShipped ? 'brought by a package of Chassis' : 'tests and build only');
  }
  summaries.push(
    `npm: ${count} packages, ${shipped.size} brought by the packages of Chassis and ${count - shipped.size} for the tests and the build only; ` +
      `${notInstalled} of another platform read in package-lock.json.`,
  );
}

// The licence of a package.json: an SPDX expression, or the old forms { type } and licenses: [{ type }], one of them to choose.
function npmLicence(manifest) {
  const { license, licenses } = manifest;
  if (typeof license === 'string') return license;
  if (license?.type) return license.type;
  if (Array.isArray(licenses) && licenses.length > 0) {
    const types = licenses.map((item) => (typeof item === 'string' ? item : item.type));
    return types.length === 1 ? types[0] : `(${types.join(' OR ')})`;
  }
  return undefined;
}

if (sides.includes('dotnet')) checkDotnet();
if (sides.includes('npm')) checkNpm();

for (const summary of summaries) console.log(summary);
if (errors.length > 0) {
  console.error(`\n${errors.length} package(s) under a licence that Chassis does not accept:`);
  for (const error of errors) console.error(`- ${error}`);
  console.error('\nAllowed: ' + [...allowed].join(', ') + '. Pin each package to a version under one of them, or replace it.');
  process.exit(1);
}
console.log('Every licence is allowed.');
