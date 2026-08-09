/**
 * Hostile-data seeder.
 *
 * Posts every payload in tests/payloads/hostile-strings.json at the live API so
 * the UI can be walked carrying worst-case content instead of tidy demo data.
 * This is what surfaces layout bugs of the class Nika reported (a 2000-char
 * unbroken description scrolling the whole /jobs document).
 *
 * LOCALHOST ONLY. Refuses to run against a non-local API — see assertLocal().
 *
 *   node tests/stress/seed-hostile.mjs
 *   node tests/stress/seed-hostile.mjs --api http://localhost:5000
 *
 * Exit code is 0 if every payload matched its `expect` contract, 1 otherwise.
 * A mismatch is a finding, not a crash — the run always completes so you get
 * the full picture in one pass.
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = path.dirname(fileURLToPath(import.meta.url));
const CORPUS = path.join(HERE, '..', 'payloads', 'hostile-strings.json');

const args = process.argv.slice(2);
const API = argValue('--api') ?? 'http://localhost:5000';

function argValue(flag) {
  const i = args.indexOf(flag);
  return i >= 0 ? args[i + 1] : undefined;
}

/**
 * The seeder creates junk data and hammers validation. Pointing it at a shared
 * or production host would pollute real data and load somebody else's box, so
 * refuse anything that is not loopback rather than trusting the caller.
 */
function assertLocal(url) {
  const { hostname } = new URL(url);
  if (!['localhost', '127.0.0.1', '::1', '[::1]'].includes(hostname)) {
    console.error(`REFUSING: ${url} is not localhost. This seeder writes junk data and is local-only.`);
    process.exit(2);
  }
}
assertLocal(API);

// ── Corpus ────────────────────────────────────────────────────────────────

const corpus = JSON.parse(fs.readFileSync(CORPUS, 'utf8'));

/** Entries carry either a literal `value` or a `repeat`+`count` generator. */
function materialise(entry) {
  return entry.value !== undefined ? entry.value : entry.repeat.repeat(entry.count);
}

/**
 * Route each payload to the field it actually probes. Most strings belong in
 * `description`, but URL-shaped injection payloads only mean something against
 * the SafeUrl-validated `imageUrls`, and traversal only means something where a
 * path is built.
 */
function targetField(entry) {
  if (entry.id === 'path-traversal') return 'imageUrls';
  const v = entry.value ?? '';
  if (/^(javascript:|data:|vbscript:|\/\/)/i.test(v)) return 'imageUrls';
  return 'description';
}

// ── HTTP ──────────────────────────────────────────────────────────────────

let token = null;

async function api(method, route, body) {
  const res = await fetch(`${API}${route}`, {
    method,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await res.text();
  let json = null;
  try {
    json = text ? JSON.parse(text) : null;
  } catch {
    /* non-JSON body (e.g. a 500 HTML page) — keep the raw text for reporting */
  }
  return { status: res.status, ok: res.ok, json, text };
}

// Fixed credentials so repeated runs reuse one account instead of littering
// the users table. Register is attempted first; a 4xx means it already exists.
const CUSTOMER = {
  firstName: 'Hostile',
  lastName: 'Seeder',
  phoneNumber: '+995591000111',
  email: 'hostile-seeder@craftnow.test',
  password: 'StressTest123!',
  role: 1, // UserRole.Customer — no JsonStringEnumConverter is configured, ints on the wire
};

async function authenticate() {
  const reg = await api('POST', '/api/v1/auth/register', CUSTOMER);
  if (reg.ok && reg.json?.accessToken) {
    console.log('registered a fresh seeder account');
    return reg.json.accessToken;
  }
  // LoginRequest's field is PhoneOrEmail, not Email — a plain `email` key
  // binds to nothing and comes back 400 "PhoneOrEmail is required".
  const login = await api('POST', '/api/v1/auth/login', {
    phoneOrEmail: CUSTOMER.email,
    password: CUSTOMER.password,
  });
  if (!login.ok || !login.json?.accessToken) {
    console.error(`could not authenticate: register ${reg.status}, login ${login.status}`);
    console.error(login.text?.slice(0, 400));
    process.exit(2);
  }
  console.log('logged in to the existing seeder account');
  return login.json.accessToken;
}

// ── Contract evaluation ───────────────────────────────────────────────────

/**
 * `expect` maps onto HTTP outcomes:
 *   reject                                  → must be 4xx (validation caught it)
 *   accept / accept-and-wrap / accept-inert → must be 2xx (stored for visual review)
 * A 5xx is always a failure: it means the input reached far enough to crash
 * something instead of being refused cleanly.
 */
function evaluate(expect, status) {
  if (status >= 500) return { pass: false, note: 'SERVER ERROR — input was not refused cleanly' };
  const wantReject = expect === 'reject';
  const got4xx = status >= 400 && status < 500;
  if (wantReject) {
    return got4xx
      ? { pass: true, note: 'rejected as expected' }
      : { pass: false, note: `expected 4xx, got ${status} — payload was ACCEPTED` };
  }
  return status >= 200 && status < 300
    ? { pass: true, note: 'accepted and stored' }
    : { pass: false, note: `expected 2xx, got ${status} — legitimate input was REFUSED` };
}

// ── Run ───────────────────────────────────────────────────────────────────

const results = [];

function record(group, entry, status, body) {
  const { pass, note } = evaluate(entry.expect, status);
  results.push({ group, id: entry.id, expect: entry.expect, status, pass, note });
  const mark = pass ? 'ok  ' : 'FAIL';
  console.log(`  ${mark} ${entry.id.padEnd(26)} ${String(status).padEnd(4)} ${note}`);
  if (!pass && body) console.log(`       ${String(body).slice(0, 200).replace(/\s+/g, ' ')}`);
}

/** A valid job, so the only variable in each request is the payload under test. */
function baseJob() {
  return {
    tradeType: 1, // Plumber
    description: 'Baseline description for the hostile seeder.',
    budget: 150,
    address: 'Saburtalo, Tbilisi',
    urgency: 1,
    contactPhone: '+995591000111',
    imageUrls: [],
  };
}

async function seedStrings() {
  console.log('\nstrings → POST /api/v1/jobrequests');
  for (const entry of corpus.strings) {
    const job = baseJob();
    const field = targetField(entry);
    const value = materialise(entry);
    if (field === 'imageUrls') job.imageUrls = [value];
    else job.description = value;

    const res = await api('POST', '/api/v1/jobrequests', job);
    record('strings', entry, res.status, res.text);
  }
}

async function seedNumbers() {
  console.log('\nnumbers → budget on POST /api/v1/jobrequests');
  for (const entry of corpus.numbers) {
    const job = baseJob();
    job.budget = entry.value;
    job.description = `Budget probe: ${entry.id}`;
    const res = await api('POST', '/api/v1/jobrequests', job);
    record('numbers', entry, res.status, res.text);
  }
}

async function seedPhones() {
  console.log('\nphones → contactPhone on POST /api/v1/jobrequests');
  for (const entry of corpus.phones) {
    const job = baseJob();
    job.contactPhone = entry.value;
    job.description = `Phone probe: ${entry.id}`;
    const res = await api('POST', '/api/v1/jobrequests', job);
    record('phones', entry, res.status, res.text);
  }
}

console.log(`seeding hostile data against ${API}`);
token = await authenticate();

await seedStrings();
await seedNumbers();
await seedPhones();

// ── Report ────────────────────────────────────────────────────────────────

const failed = results.filter((r) => !r.pass);
const server500 = results.filter((r) => r.status >= 500);

console.log('\n' + '─'.repeat(72));
console.log(`${results.length} payloads | ${results.length - failed.length} matched contract | ${failed.length} mismatched`);
if (server500.length) console.log(`${server500.length} produced a 5xx — these are the urgent ones`);

if (failed.length) {
  console.log('\nmismatches:');
  for (const f of failed) console.log(`  ${f.group}/${f.id} — expected ${f.expect}, HTTP ${f.status}: ${f.note}`);
}

console.log('\nNow walk the UI with this data in place:');
console.log('  /jobs  /dashboard  /craftsmen/[id]  /messages  /admin/jobs');
console.log('Check each at 320/375/768/1024/1440 in ka, en and ru.');
console.log('Then: node tests/stress/check-overflow.mjs');

process.exit(failed.length ? 1 : 0);
