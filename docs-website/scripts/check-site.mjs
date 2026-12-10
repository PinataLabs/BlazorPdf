// Drives the built site in headless Chromium. Run `pnpm run serve` first, then `node scripts/check-site.mjs [origin]`.
// It reuses the Playwright install of tests/e2e, so run `pnpm install` there once.
import {mkdirSync} from 'node:fs';
import {createRequire} from 'node:module';
import {dirname, join, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';

const siteRoot = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(join(siteRoot, '../tests/e2e/package.json'));
const {chromium, expect} = require('@playwright/test');

const origin = process.argv[2] ?? 'http://localhost:3000';
const site = `${origin}/BlazorPdf`;
const shots = join(siteRoot, '.verify', 'screenshots');
mkdirSync(shots, {recursive: true});

const browser = await chromium.launch();
let failed = false;

function step(name, ok, detail = '') {
  console.log(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? `: ${detail}` : ''}`);
  failed ||= !ok;
}

async function checkViewer(frame, problems, label) {
  const root = frame.locator('.pdfv');
  await expect(root).toHaveAttribute('data-pdfv-state', 'loaded', {timeout: 60_000});
  await expect(frame.locator('.pdfv-page-count')).toHaveText('12');
  step(`${label}: page count shows 12 (rendered as / 12)`, true);

  await root.getByRole('button', {name: 'Next page', exact: true}).click();
  await expect(frame.locator('.pdfv-page-input')).toHaveValue('2');
  await expect(root.locator('.page').first()).toBeVisible();
  const log = frame.getByTestId('event-log');
  await expect(log).toContainText('OnLoaded');
  await expect(log).toContainText('OnPageChanged: 1 to 2');
  step(`${label}: next page works and the log has OnLoaded and OnPageChanged`, true);

  await root.getByRole('button', {name: 'Find in document', exact: true}).click();
  await frame.getByPlaceholder('Find in document').fill('pdfjs');
  await expect(log).toContainText(/OnFindResult: "pdfjs" Found [1-9]\d*\/[1-9]/);
  step(`${label}: find returns matches`, true);
  step(`${label}: no console or page errors`, problems.length === 0, problems.join(' | '));
}

for (const scheme of ['light', 'dark']) {
  const context = await browser.newContext({colorScheme: scheme, viewport: {width: 1280, height: 900}});

  const direct = await context.newPage();
  const problems = [];
  direct.on('pageerror', (error) => problems.push(error.message));
  direct.on('console', (message) => message.type() === 'error' && problems.push(message.text()));
  await direct.goto(`${site}/demo/`);
  await checkViewer(direct, problems, `${scheme} /demo/`);
  await direct.screenshot({path: join(shots, `demo-${scheme}.png`)});

  const docs = await context.newPage();
  const docProblems = [];
  docs.on('pageerror', (error) => docProblems.push(error.message));
  await docs.goto(`${site}/`);
  await docs.screenshot({path: join(shots, `home-${scheme}.png`)});
  await docs.goto(`${site}/configuration`);
  await docs.screenshot({path: join(shots, `configuration-${scheme}.png`)});
  await docs.goto(`${site}/live-demo`);
  const frame = docs.frameLocator('iframe[title="BlazorPdf live demo"]');
  await expect(frame.locator('.pdfv')).toHaveAttribute('data-pdfv-state', 'loaded', {timeout: 60_000});
  await expect(frame.locator('.pdfv-page-count')).toHaveText('12');
  await expect(frame.locator('.pdfv .page').first()).toBeVisible();
  await expect(frame.locator('.pdfv .page canvas').first()).toBeVisible();
  step(`${scheme} live demo page: iframe shows the viewer`, docProblems.length === 0, docProblems.join(' | '));
  await docs.screenshot({path: join(shots, `live-demo-${scheme}.png`)});

  await context.close();
}

await browser.close();
console.log(`Screenshots in ${shots}`);
process.exit(failed ? 1 : 0);
