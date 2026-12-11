// Checks what makes each library of projects/ publishable as it is: its package.json (name, the placeholder of the version, licence,
// repository, public access, peer dependencies only) and its imports, which name only the packages that its package.json declares and
// never a file outside the library. Run by npm run lint, before ESLint.
import { existsSync, readdirSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { placeholder } from './version.mjs';

const workspace = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const projects = path.join(workspace, 'projects');
const scope = '@vincentaugerot/';

// The version is written nowhere in the sources: it comes from the git tag, and tools/build.mjs writes it in dist/ (tools/version.mjs).
const errors = [];

const libraries = readdirSync(projects, { withFileTypes: true })
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name);

for (const library of libraries) {
  const root = path.join(projects, library);
  const where = `projects/${library}`;
  const fail = (message) => errors.push(`${where}: ${message}`);
  const manifest = JSON.parse(readFileSync(path.join(root, 'package.json'), 'utf8'));

  if (!library.startsWith('chassis-')) fail('a library of Chassis is named chassis-*.');
  if (manifest.name !== scope + library) fail(`name is ${manifest.name}, expected ${scope + library}.`);
  if (manifest.version !== placeholder) fail(`version is ${manifest.version}, expected ${placeholder}: the build writes the real one.`);
  if (manifest.license !== 'MIT') fail('license is not MIT.');
  if (manifest.publishConfig?.access !== 'public') fail('publishConfig.access is not public.');
  if (manifest.repository?.directory !== `npm/${where}`) fail(`repository.directory is not npm/${where}.`);
  if (manifest.dependencies || manifest.optionalDependencies) fail('only peerDependencies: the application installs them.');
  if (!existsSync(path.join(root, 'README.md'))) fail('no README.md.');

  const peers = manifest.peerDependencies ?? {};
  for (const [name, range] of Object.entries(peers)) {
    if (name.startsWith(scope) && range !== placeholder) fail(`${name} is ${range}, expected ${placeholder}: the build writes the one version.`);
  }

  for (const file of sourceFiles(path.join(root, 'src'))) {
    const relative = path.relative(workspace, file);
    for (const specifier of importsOf(readFileSync(file, 'utf8'))) {
      if (specifier.startsWith('.')) {
        const target = path.resolve(path.dirname(file), specifier);
        if (!target.startsWith(root + path.sep)) errors.push(`${relative}: ${specifier} is outside ${where}.`);
        continue;
      }
      const name = packageName(specifier);
      if (!(name in peers)) errors.push(`${relative}: ${specifier} is not among the peerDependencies of ${where}.`);
    }
  }
}

if (errors.length > 0) {
  console.error(errors.join('\n'));
  process.exit(1);
}
console.log(`${libraries.length} libraries checked.`);

// The TypeScript files of a library that are published: its tests are left out.
function* sourceFiles(directory) {
  for (const entry of readdirSync(directory, { withFileTypes: true })) {
    const file = path.join(directory, entry.name);
    if (entry.isDirectory()) yield* sourceFiles(file);
    else if (entry.name.endsWith('.ts') && !entry.name.endsWith('.spec.ts')) yield file;
  }
}

function importsOf(source) {
  const pattern = /(?:^|[\s;])(?:import|export)\s+(?:[^'";]*?\sfrom\s+)?['"]([^'"]+)['"]|import\(\s*['"]([^'"]+)['"]\s*\)/g;
  return [...source.matchAll(pattern)].map((match) => match[1] ?? match[2]);
}

function packageName(specifier) {
  const parts = specifier.split('/');
  return specifier.startsWith('@') ? parts.slice(0, 2).join('/') : parts[0];
}
