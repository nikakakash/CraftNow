/**
 * Horizontal-overflow sweep.
 *
 * Walks every page at 5 viewport widths in all 3 languages and asserts the
 * document never scrolls horizontally. The check is mechanical:
 *
 *     document.documentElement.scrollWidth > clientWidth   →   defect
 *
 * Anything non-zero is a bug — a page that scrolls sideways on a phone is
 * broken regardless of how it got that way. When overflow is found the script
 * also reports the widest offending elements, so the fix has a target instead
 * of a bisect.
 *
 * Run the seeder first so pages carry worst-case content:
 *     node tests/stress/seed-hostile.mjs
 *     node tests/stress/check-overflow.mjs
 *
 *     --web http://localhost:3000   base URL
 *     --pages /jobs,/discover       restrict to specific pages
 *     --widths 375,1440             restrict to specific widths
 *     --langs ka                    restrict to specific languages
 *     --shots <dir>                 save a PNG for every failing combination
 */

import fs from 'node:fs';
import { launchChrome, openPage } from './lib/cdp.mjs';

const args = process.argv.slice(2);
const arg = (flag, fallback) => {
  const i = args.indexOf(flag);
  return i >= 0 ? args[i + 1] : fallback;
};

const WEB = arg('--web', 'http://localhost:3000');
const SHOTS = arg('--shots', null);

const WIDTHS = arg('--widths', '320,375,768,1024,1440').split(',').map(Number);
const LANGS = arg('--langs', 'ka,en,ru').split(',');
const PAGES = arg(
  '--pages',
  ['/', '/discover', '/jobs', '/jobs/new', '/services', '/craftsmen', '/messages', '/settings', '/pricing', '/faq', '/about', '/contact'].join(','),
).split(',');

if (SHOTS) fs.mkdirSync(SHOTS, { recursive: true });

/**
 * Runs in the page. Returns the overflow delta plus the worst offenders.
 *
 * `getBoundingClientRect().right` is measured against the documentElement
 * width rather than scrollWidth, because an element can overhang without
 * itself being scrollable. Elements inside a legitimately scrollable
 * container (overflow-x auto/scroll) are excluded — a table that scrolls
 * inside its own box is correct behaviour, not a defect.
 */
const PROBE = `(() => {
  const de = document.documentElement;
  const limit = de.clientWidth;
  const overflow = de.scrollWidth - limit;

  const inScrollable = (el) => {
    for (let p = el.parentElement; p; p = p.parentElement) {
      const ox = getComputedStyle(p).overflowX;
      if (ox === 'auto' || ox === 'scroll') return true;
    }
    return false;
  };

  const offenders = [];
  if (overflow > 0) {
    for (const el of document.querySelectorAll('*')) {
      const r = el.getBoundingClientRect();
      if (r.width === 0 || r.height === 0) continue;
      if (inScrollable(el)) continue;

      // Two distinct failure shapes, and the second is the one that matters
      // for unwrappable text:
      //
      //   BOX  — the element's own box extends past the viewport. Caught by
      //          getBoundingClientRect().
      //   TEXT — the element's box fits, but its content paints outside it.
      //          An unbreakable 2000-char token does exactly this: the <p>
      //          keeps its container width while the glyphs run off-screen,
      //          so rect.right looks innocent and only scrollWidth betrays it.
      //          This was the actual cause of the reported /jobs bug, and a
      //          rect-only probe reports the wrong elements entirely.
      const boxOverflow = r.right > limit + 1;

      // An element that clips its own overflow is contained by definition.
      // Tailwind's truncate (overflow:hidden + nowrap) always reports
      // scrollWidth > clientWidth and is working exactly as intended, so
      // counting those would bury the real cause under every truncated
      // label on the page.
      const ownOverflowX = getComputedStyle(el).overflowX;
      const clipsItself = ownOverflowX !== 'visible';
      const textOverflow = !clipsItself && el.clientWidth > 0 && el.scrollWidth > el.clientWidth + 1;

      if (!boxOverflow && !textOverflow) continue;

      offenders.push({
        kind: boxOverflow ? 'BOX' : 'TEXT',
        tag: el.tagName.toLowerCase(),
        cls: (typeof el.className === 'string' ? el.className : '').slice(0, 70),
        right: Math.round(r.right),
        width: Math.round(r.width),
        excess: boxOverflow ? Math.round(r.right - limit) : el.scrollWidth - el.clientWidth,
        text: (el.textContent || '').trim().slice(0, 40),
      });
    }
    // Worst excess first — TEXT offenders are usually the root cause and BOX
    // offenders are often just absolutely-positioned things pinned to a
    // document that some other element already made too wide.
    offenders.sort((a, b) => b.excess - a.excess);
  }

  return { limit, scrollWidth: de.scrollWidth, overflow, offenders: offenders.slice(0, 4) };
})()`;

/**
 * Some overflow only exists in a state you have to reach by interacting.
 * The reported /jobs bug is exactly this: collapsed cards use `truncate` and
 * measure clean, and the unwrappable description only renders once a card is
 * expanded. A load-only sweep gives a false all-clear, so each route may
 * declare follow-up states to measure.
 *
 * Each step returns a string describing what it did, or null if the state was
 * not reachable on this page (no data seeded, wrong role, etc).
 */
const INTERACTIONS = {
  '/jobs': [
    {
      name: 'card expanded',
      script: `(() => {
        const cards = [...document.querySelectorAll('article')];
        if (!cards.length) return null;
        // Prefer the longest card text — that is the worst case on the page.
        const target = cards.reduce((a, b) => ((a.textContent||'').length >= (b.textContent||'').length ? a : b));
        target.click();
        return 'expanded card (' + (target.textContent||'').length + ' chars)';
      })()`,
    },
  ],
};

const chrome = await launchChrome();
const page = await openPage(chrome.port);

const failures = [];
let checked = 0;

console.log(`overflow sweep — ${PAGES.length} pages x ${WIDTHS.length} widths x ${LANGS.length} langs = ${PAGES.length * WIDTHS.length * LANGS.length} checks`);
console.log(`target: ${WEB}`);
console.log(`pages: ${JSON.stringify(PAGES)} widths: ${JSON.stringify(WIDTHS)} langs: ${JSON.stringify(LANGS)}\n`);

try {
  for (const lang of LANGS) {
    // The app reads its language from localStorage; set it before any
    // navigation so the first paint is already in the right language.
    await page.goto(`${WEB}/`, { waitMs: 600 });
    await page.evaluate(`localStorage.setItem('language', ${JSON.stringify(lang)}); true`);

    for (const route of PAGES) {
      for (const width of WIDTHS) {
        await page.setViewport(width);
        await page.goto(`${WEB}${route}`, { waitMs: 1000 });

        // Measure on load, then again in each declared interactive state.
        const states = [{ label: route, run: null }, ...(INTERACTIONS[route] ?? []).map((s) => ({ label: `${route} [${s.name}]`, run: s.script }))];

        for (const state of states) {
          if (state.run) {
            let did = null;
            try {
              did = await page.evaluate(state.run);
            } catch (err) {
              console.log(`  ERR  ${lang} ${String(width).padEnd(5)} ${state.label} — interaction failed: ${err.message}`);
              continue;
            }
            if (did === null) continue; // state not reachable with current data
            await new Promise((r) => setTimeout(r, 900)); // let the expansion paint
          }

          let result;
          try {
            result = await page.evaluate(PROBE);
          } catch (err) {
            console.log(`  ERR  ${lang} ${String(width).padEnd(5)} ${state.label} — ${err.message}`);
            continue;
          }
          checked++;

          if (result.overflow > 0) {
            failures.push({ lang, width, route: state.label, ...result });
            console.log(`  FAIL ${lang} ${String(width).padEnd(5)} ${state.label.padEnd(24)} +${result.overflow}px (scrollWidth ${result.scrollWidth} vs ${result.limit})`);
            for (const o of result.offenders) {
              console.log(`         [${o.kind}] <${o.tag} class="${o.cls}"> excess=${o.excess}px ${o.text ? `"${o.text}"` : ''}`);
            }
            if (SHOTS) {
              const name = `${lang}-${width}-${state.label.replace(/[/\s[\]]/g, '_')}.png`;
              await page.screenshot(`${SHOTS}/${name}`);
            }
          }
        }
      }
    }
    console.log(`  ${lang} done`);
  }
} finally {
  page.close();
  await chrome.close();
}

console.log('\n' + '─'.repeat(72));
console.log(`${checked} checks | ${checked - failures.length} clean | ${failures.length} overflowing`);

if (failures.length) {
  const byRoute = {};
  for (const f of failures) (byRoute[f.route] ??= []).push(`${f.lang}@${f.width}(+${f.overflow})`);
  console.log('\nby page:');
  for (const [route, hits] of Object.entries(byRoute)) console.log(`  ${route.padEnd(14)} ${hits.join(' ')}`);
  if (SHOTS) console.log(`\nscreenshots: ${SHOTS}`);
}

process.exit(failures.length ? 1 : 0);
