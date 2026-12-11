// Builds every library of projects/ into dist/, a library after those it imports (chassis-monitoring after chassis-auth), then adds
// the licence of the repository to each, which Angular does not copy from outside the workspace.
import { execFileSync } from 'node:child_process';
import { copyFileSync, readFileSync, readdirSync } from 'node:fs';

const libraries = readdirSync('projects', { withFileTypes: true })
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name);
const peers = (library) =>
  Object.keys(JSON.parse(readFileSync(`projects/${library}/package.json`, 'utf8')).peerDependencies ?? {});

const built = new Set();
const build = (library) => {
  if (built.has(library)) return;
  for (const peer of peers(library)) {
    const local = peer.replace('@vincentaugerot/', '');
    if (peer.startsWith('@vincentaugerot/') && libraries.includes(local)) build(local);
  }
  execFileSync('npx', ['ng', 'build', library, ...process.argv.slice(2)], { stdio: 'inherit' });
  copyFileSync('../LICENSE', `dist/${library}/LICENSE`);
  built.add(library);
};
libraries.forEach(build);
