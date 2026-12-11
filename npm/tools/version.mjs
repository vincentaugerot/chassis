// The one version of every package of the repository, .NET and npm alike. It is written nowhere in the sources: MinVer reads it
// from the last git tag v* (src/Directory.Build.props), and this module asks MinVer, through the .NET SDK, so that the npm packages
// carry exactly the version of the NuGet packages built from the same commit. The package.json of a library holds a placeholder,
// written again with the real version in dist/ by tools/build.mjs.
import { execFileSync } from 'node:child_process';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const placeholder = '0.0.0-dev';

const repository = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
// Any project of src/ will do: MinVer is set once for all of them. This one has no dependency, so its restore is the quickest.
const project = path.join(repository, 'src', 'Chassis.Csv', 'Chassis.Csv.csproj');
const semver = /^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?(?:\+[0-9A-Za-z.-]+)?$/;

export function chassisVersion() {
  const output = execFileSync(
    'dotnet',
    ['msbuild', project, '-restore', '-t:MinVer', '-getProperty:MinVerVersion', '-nologo', '-verbosity:quiet'],
    { cwd: repository, encoding: 'utf8', stdio: ['ignore', 'pipe', 'inherit'] },
  );
  const version = output.trim().split(/\r?\n/).at(-1)?.trim() ?? '';
  if (!semver.test(version)) throw new Error(`MinVer gave no version: ${JSON.stringify(output)}.`);
  return version;
}

// Run alone, prints the version: node tools/version.mjs.
if (process.argv[1] === fileURLToPath(import.meta.url)) console.log(chassisVersion());
