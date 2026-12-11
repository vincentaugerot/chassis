// Prints the section of CHANGELOG.md for a version, without its title: the notes of its GitHub release. Fails when the section is
// missing or says nothing, so that a version is never released without its lines.
//
//   node tools/release-notes.mjs 0.1.0-preview.2     the section "## 0.1.0-preview.2 - <date>"
//   node tools/release-notes.mjs Unreleased          the section "## Unreleased", for a dry run
import { readFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const version = process.argv[2];
if (!version) {
  console.error('Usage: node tools/release-notes.mjs <version|Unreleased>');
  process.exit(2);
}

const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const lines = readFileSync(path.join(repository, 'CHANGELOG.md'), 'utf8').split(/\r?\n/);
const title = (line) => line.startsWith('## ') && (line === `## ${version}` || line.startsWith(`## ${version} `));
const start = lines.findIndex(title);
if (start < 0) {
  console.error(`CHANGELOG.md has no section "## ${version}": move the lines of Unreleased under it before tagging (docs/releasing.md).`);
  process.exit(1);
}
const end = lines.findIndex((line, index) => index > start && line.startsWith('## '));
const notes = lines.slice(start + 1, end < 0 ? undefined : end).join('\n').trim();
if (!/^- /m.test(notes)) {
  console.error(`The section "## ${version}" of CHANGELOG.md has no line.`);
  process.exit(1);
}
console.log(notes);
