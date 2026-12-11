// Packs each library built in dist/ into artifacts/, as npm publish would send it. Publishes nothing.
import { execFileSync } from 'node:child_process';
import { mkdirSync, readdirSync } from 'node:fs';

const libraries = readdirSync('dist', { withFileTypes: true }).filter((entry) => entry.isDirectory());
if (libraries.length === 0) throw new Error('Nothing in dist/: run npm run build first.');
mkdirSync('artifacts', { recursive: true });
for (const library of libraries) {
  execFileSync('npm', ['pack', `./dist/${library.name}`, '--pack-destination', 'artifacts'], { stdio: 'inherit' });
}
