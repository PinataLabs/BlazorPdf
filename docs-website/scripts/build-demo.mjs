// Publishes samples/BlazorPdf.WasmDemo and copies it to static/demo, so the docs site can host the live demo.
import {spawnSync} from 'node:child_process';
import {cpSync, existsSync, mkdtempSync, readFileSync, readdirSync, rmSync, statSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const siteRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const project = resolve(siteRoot, '../samples/BlazorPdf.WasmDemo/BlazorPdf.WasmDemo.csproj');
const target = join(siteRoot, 'static', 'demo');
const baseHref = '/BlazorPdf/demo/';

const publishDir = mkdtempSync(join(tmpdir(), 'blazorpdf-demo-'));
try {
  const result = spawnSync('dotnet', ['publish', project, '-c', 'Release', '-o', publishDir], { // NOSONAR: a local build script runs the developer's own dotnet from PATH.
    stdio: 'inherit',
  });
  if (result.status !== 0) {
    throw new Error(`dotnet publish failed with exit code ${result.status}`);
  }

  const wwwroot = join(publishDir, 'wwwroot');
  rmSync(target, {recursive: true, force: true});
  // The static host serves the plain files, so the precompressed copies only add weight.
  cpSync(wwwroot, target, {recursive: true, filter: (source) => !/\.(br|gz)$/.test(source)});

  // The publish succeeds without the library's wwwroot when the client was built after MSBuild evaluated the library.
  if (!existsSync(join(target, '_content', 'PinataLabs.BlazorPdf', 'blazorpdf.js'))) {
    throw new Error('The published demo is missing _content/PinataLabs.BlazorPdf/blazorpdf.js');
  }

  const index = join(target, 'index.html');
  const html = readFileSync(index, 'utf8');
  const rewritten = html.replace(/<base href="[^"]*"\s*\/?>/, `<base href="${baseHref}" />`);
  if (rewritten === html && !html.includes(`<base href="${baseHref}"`)) {
    throw new Error('index.html has no <base href> to rewrite');
  }
  writeFileSync(index, rewritten);

  console.log(`Demo copied to ${target} (${countFiles(target)} files)`);
} finally {
  rmSync(publishDir, {recursive: true, force: true});
}

function countFiles(directory) {
  return readdirSync(directory).reduce((total, name) => {
    const path = join(directory, name);
    return total + (statSync(path).isDirectory() ? countFiles(path) : 1);
  }, 0);
}
