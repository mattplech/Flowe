// SPDX-License-Identifier: AGPL-3.0-or-later

// Runs ADR 0023's measurement protocol on the desktop: Chromium (Playwright's build) with a 4×
// CPU slowdown, boards of 500 tasks, time to first render and frame times while dragging.
//
//   npm run measure                  every configuration, both libraries, three runs each
//   npm run measure -- --quick       one run each
//   npm run measure -- --lib=core    one library
//   npm run measure -- --headed      watch it
//
// It builds nothing: run `npm run build` first. It starts `vite preview` itself and writes the
// results to measure/results.json as well as printing a table.

import { chromium, type Page } from '@playwright/test';
import { spawn } from 'node:child_process';
import { writeFileSync } from 'node:fs';

declare global {
  interface Window {
    __dnd?: { firstRenderMs: number | null; last: Stats | null; history: Stats[] };
  }
}

interface Stats {
  label: string;
  frames: number;
  max: number;
  p95: number;
  over50: number;
  durationMs: number;
  long: string[];
}

interface Scenario {
  name: string;
  columns: string;
  virtualize: string;
  plain: 'motion' | 'css';
  /** Length of the column the drag starts in and returns to. */
  plainLength: number | null;
}

const args = new Set(process.argv.slice(2));
const runs = args.has('--quick') ? 1 : 3;
const libraries = ['core', 'react'].filter(
  (lib) => !process.argv.some((a) => a.startsWith('--lib=')) || args.has(`--lib=${lib}`),
);
const port = 4173;
const cpuSlowdown = 4;

// The protocol's two boards, plain and virtualized, and a sweep of plain column lengths: each
// board has 500 tasks, one plain column of the given length and the rest virtualized, and the drag
// runs in the plain column. The threshold is half the shortest length that misses the target.
const sweep = [25, 50, 100, 150, 200, 300];
const scenarios: Scenario[] = (['motion', 'css'] as const).flatMap((plain) => [
  { name: `1×500 plain, ${plain}`, columns: '1x500', virtualize: 'none', plain, plainLength: 500 },
  { name: `5×100 plain, ${plain}`, columns: '5x100', virtualize: 'none', plain, plainLength: 100 },
  ...sweep.map((length) => ({
    name: `plain ${String(length)}, ${plain} + virtualized ${String(500 - length)}`,
    columns: `${String(length)}p,${String(500 - length)}v`,
    virtualize: '50',
    plain,
    plainLength: length,
  })),
]);
scenarios.splice(
  0,
  0,
  { name: '1×500 virtualized', columns: '1x500', virtualize: '0', plain: 'css', plainLength: null },
  { name: '5×100 virtualized', columns: '5x100', virtualize: '0', plain: 'css', plainLength: null },
);

async function waitForServer(url: string): Promise<void> {
  for (let attempt = 0; attempt < 50; attempt++) {
    try {
      if ((await fetch(url)).ok) return;
    } catch {
      // Not up yet.
    }
    await new Promise((resolve) => setTimeout(resolve, 200));
  }
  throw new Error(`The preview server didn't start at ${url}.`);
}

/** A mouse drag at about 60 pointer events per second: down the column, across to the next
 * column (if any), back, and a drop. */
async function drag(page: Page): Promise<Stats> {
  const handle = page.locator('[data-card-id="t3"] .card-handle');
  const box = await handle.boundingBox();
  if (!box) throw new Error('Card t3 is not on screen.');
  let x = box.x + 40;
  let y = box.y + 10;
  await page.mouse.move(x, y);
  await page.mouse.down();
  const step = async (dx: number, dy: number, count: number) => {
    for (let i = 0; i < count; i++) {
      x += dx;
      y += dy;
      await page.mouse.move(x, y);
      await page.waitForTimeout(16);
    }
  };
  await step(0, 2, 5);
  await step(0, 12, 40);
  await step(0, -12, 20);
  await step(16, 0, 20);
  await step(-16, 0, 20);
  await step(0, 6, 20);
  await page.mouse.up();
  await page.waitForFunction(
    () => (window.__dnd?.history.length ?? 0) > 0 && !document.querySelector('.overlay'),
  );
  const stats = await page.evaluate(() => window.__dnd?.last);
  if (!stats) throw new Error('No drag was measured.');
  return stats;
}

function median(values: number[]): number {
  const sorted = [...values].sort((a, b) => a - b);
  return sorted[Math.floor(sorted.length / 2)] ?? 0;
}

async function isUp(url: string): Promise<boolean> {
  try {
    return (await fetch(url)).ok;
  } catch {
    return false;
  }
}

// A preview server that is already running (e.g. for the phone) is used as it is.
const url = `http://localhost:${String(port)}/`;
const server = (await isUp(url))
  ? null
  : spawn(
      process.execPath,
      ['node_modules/vite/bin/vite.js', 'preview', '--port', String(port), '--strictPort'],
      {
        stdio: 'ignore',
      },
    );

try {
  await waitForServer(url);
  const browser = await chromium.launch({ headless: !args.has('--headed') });
  const version = browser.version();
  const results = [];
  for (const library of libraries) {
    for (const scenario of scenarios) {
      const firstRender: number[] = [];
      const p95: number[] = [];
      const max: number[] = [];
      const over50: number[] = [];
      for (let run = 0; run < runs; run++) {
        const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
        const cdp = await page.context().newCDPSession(page);
        await cdp.send('Emulation.setCPUThrottlingRate', { rate: cpuSlowdown });
        await page.goto(
          `http://localhost:${String(port)}/?lib=${library}&columns=${scenario.columns}&virtualize=${scenario.virtualize}&plain=${scenario.plain}`,
        );
        await page.waitForFunction(() => window.__dnd?.firstRenderMs != null);
        firstRender.push((await page.evaluate(() => window.__dnd?.firstRenderMs)) ?? 0);
        await page.waitForTimeout(500);
        const stats = await drag(page);
        p95.push(stats.p95);
        max.push(stats.max);
        over50.push(stats.over50);
        if (args.has('--trace') && stats.long.length > 0)
          console.log(`  long frames: ${stats.long.join('; ')}`);
        await page.close();
      }
      const row = {
        library,
        scenario: scenario.name,
        plain: scenario.plain,
        plainLength: scenario.plainLength,
        firstRenderMs: median(firstRender),
        p95: median(p95),
        max: median(max),
        over50: median(over50),
        // The 95th percentile counts as "at frame rate" up to 17 ms: a 60 Hz frame is 16.7 ms and
        // requestAnimationFrame timestamps jitter by a fraction of a millisecond.
        passed: median(max) <= 50 && median(p95) <= 17,
      };
      results.push(row);
      console.log(
        `${library.padEnd(6)} ${scenario.name.padEnd(42)} first render ${String(row.firstRenderMs).padStart(5)} ms  p95 ${String(row.p95).padStart(5)} ms  max ${String(row.max).padStart(5)} ms  >50 ms ${String(row.over50).padStart(2)}  ${row.passed ? 'pass' : 'MISS'}`,
      );
    }
  }
  writeFileSync(
    new URL('./results.json', import.meta.url),
    JSON.stringify(
      { date: new Date().toISOString(), chromium: version, cpuSlowdown, runs, results },
      null,
      2,
    ) + '\n',
  );
  console.log(
    `Chromium ${version}, ${String(cpuSlowdown)}× CPU slowdown, median of ${String(runs)} run(s).`,
  );
  await browser.close();
} finally {
  server?.kill();
}
