// Builds every library of projects/ into dist/, a library after those it imports (chassis-monitoring after chassis-auth), then adds
// the licence of the repository to each, which Angular does not copy from outside the workspace, and writes the version of the
// repository (tools/version.mjs) in its package.json, in place of the placeholder of the sources.
import { execFileSync } from 'node:child_process';
import { copyFileSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { chassisVersion, placeholder } from './version.mjs';

const scope = '@vincentaugerot/';
const version = chassisVersion();
console.log(`Version ${version}, from MinVer.`);

const libraries = readdirSync('projects', { withFileTypes: true })
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name);
const peers = (library) =>
  Object.keys(JSON.parse(readFileSync(`projects/${library}/package.json`, 'utf8')).peerDependencies ?? {});

// The version of the library, and that of each library of Chassis it depends on: they share one version.
const stamp = (library) => {
  const file = `dist/${library}/package.json`;
  const manifest = JSON.parse(readFileSync(file, 'utf8'));
  if (manifest.version !== placeholder) throw new Error(`${file}: version ${manifest.version}, expected ${placeholder}.`);
  manifest.version = version;
  for (const name of Object.keys(manifest.peerDependencies ?? {})) {
    if (name.startsWith(scope)) manifest.peerDependencies[name] = version;
  }
  writeFileSync(file, `${JSON.stringify(manifest, null, 2)}\n`);
};

const built = new Set();
const build = (library) => {
  if (built.has(library)) return;
  for (const peer of peers(library)) {
    const local = peer.replace(scope, '');
    if (peer.startsWith(scope) && libraries.includes(local)) build(local);
  }
  execFileSync('npx', ['ng', 'build', library, ...process.argv.slice(2)], { stdio: 'inherit' });
  copyFileSync('../LICENSE', `dist/${library}/LICENSE`);
  stamp(library);
  built.add(library);
};
libraries.forEach(build);
