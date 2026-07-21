#!/usr/bin/env node
/**
 * i18n parity checker for CraftNow.
 *
 * Enforces the rule in .claude/rules/frontend.md: every translation key must
 * exist in ALL THREE dictionaries (ka, en, ru). Reports per-locale missing
 * keys and exits non-zero if any gap exists — safe for CI and the /sync-i18n
 * skill (report-only; it never writes to the dicts).
 *
 * The dicts are TypeScript (`import type` + `export default <object>`), so we
 * transpile each with the already-installed `typescript` compiler and evaluate
 * the self-contained CJS output in a sandbox — no ts-node/tsx dependency.
 *
 * Usage:  node scripts/check-i18n.mjs   (run from src/web)
 */
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { dirname, join } from 'node:path';
import vm from 'node:vm';
import ts from 'typescript';

const here = dirname(fileURLToPath(import.meta.url));
const dictsDir = join(here, '..', 'src', 'lib', 'i18n', 'dicts');
const LOCALES = ['ka', 'en', 'ru'];

/** Transpile a dict .ts file and return its default-exported object. */
function loadDict(locale) {
  const file = join(dictsDir, `${locale}.ts`);
  const source = readFileSync(file, 'utf8');
  const js = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS, target: ts.ScriptTarget.ES2020 },
  }).outputText;

  const exportsObj = {};
  const sandbox = {
    exports: exportsObj,
    module: { exports: exportsObj },
    Object,
    Array,
    require: () => { throw new Error(`unexpected require() in ${locale}.ts`); },
  };
  vm.runInNewContext(js, sandbox, { filename: file });
  const dict = sandbox.module.exports.default ?? sandbox.exports.default ?? sandbox.exports;
  if (!dict || typeof dict !== 'object') {
    throw new Error(`Could not load a dictionary object from ${locale}.ts`);
  }
  return dict;
}

/** Collect the set of leaf key paths (a leaf = any non-plain-object value). */
function collectPaths(obj, prefix, out) {
  for (const [key, value] of Object.entries(obj)) {
    const path = prefix ? `${prefix}.${key}` : key;
    if (value && typeof value === 'object' && !Array.isArray(value)) {
      collectPaths(value, path, out);
    } else {
      out.add(path);
    }
  }
}

const paths = {};
for (const locale of LOCALES) {
  const set = new Set();
  collectPaths(loadDict(locale), '', set);
  paths[locale] = set;
}

// Reference = the union of every key seen in any locale. Anything not present
// in all three is a gap (this symmetrically catches keys unique to one dict).
const union = new Set();
for (const locale of LOCALES) for (const p of paths[locale]) union.add(p);

let totalMissing = 0;
const report = [];
for (const locale of LOCALES) {
  const missing = [...union].filter((p) => !paths[locale].has(p)).sort();
  totalMissing += missing.length;
  report.push({ locale, count: paths[locale].size, missing });
}

console.log('i18n parity check — dicts: ka, en, ru');
console.log(`  union of keys: ${union.size}`);
for (const { locale, count, missing } of report) {
  if (missing.length === 0) {
    console.log(`  ✓ ${locale}: ${count} keys (complete)`);
  } else {
    console.log(`  ✗ ${locale}: ${count} keys, MISSING ${missing.length}:`);
    for (const p of missing) console.log(`      - ${p}`);
  }
}

if (totalMissing > 0) {
  console.error(`\nFAIL: ${totalMissing} missing key(s). Every key must exist in all three dicts.`);
  process.exit(1);
}
console.log('\nPASS: all keys present in every dictionary.');
