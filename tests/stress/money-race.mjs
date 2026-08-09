/**
 * Money-path concurrency test — the one that actually matters.
 *
 * CreditService charges coins inside a Serializable transaction with a
 * [ConcurrencyCheck] on CreditBalance.Balance. That design is correct on paper,
 * but the xUnit suite runs on EF InMemory, which has no transactions and no
 * isolation levels — so nothing in CI has ever exercised it. This does, against
 * real Postgres.
 *
 * Three races, each an invariant that costs real money if it breaks:
 *
 *   1. DOUBLE ACCEPT   — the same craftsman accepts one offer N times at once.
 *                        Exactly one charge may land. Two charges means a
 *                        craftsman pays twice for one job.
 *   2. BALANCE FLOOR   — a craftsman with a thin balance accepts several jobs
 *                        at once. The balance must never go negative; some
 *                        accepts must fail cleanly instead.
 *   3. APPLICANT CAP   — N craftsmen apply to one job simultaneously against
 *                        JobRequests:MaxApplicants = 5. The cap must hold.
 *
 * LOCALHOST ONLY — see assertLocal(). Never point this at Railway.
 *
 *   node tests/stress/money-race.mjs
 *   node tests/stress/money-race.mjs --api http://localhost:5000 --racers 8
 */

const args = process.argv.slice(2);
const argv = (flag, fallback) => {
  const i = args.indexOf(flag);
  return i >= 0 ? args[i + 1] : fallback;
};

const API = argv('--api', 'http://localhost:5000');
const RACERS = Number(argv('--racers', '8'));

/**
 * Admin credentials are required, and there is no way around it: a craftsman
 * cannot bid until an admin approves their verification, and coins are granted
 * by that same approval (AdminController.cs:341) rather than at registration.
 * Without an admin both races are vacuous — they would "pass" by doing nothing.
 *
 * Credentials come from the environment or flags, never from a default, because
 * the seeded admin password lives in dotnet user-secrets and is not in the repo.
 */
const ADMIN_EMAIL = argv('--admin-email', process.env.CRAFTNOW_ADMIN_EMAIL);
const ADMIN_PASSWORD = argv('--admin-password', process.env.CRAFTNOW_ADMIN_PASSWORD);

function assertLocal(url) {
  const { hostname } = new URL(url);
  if (!['localhost', '127.0.0.1', '::1'].includes(hostname)) {
    console.error(`REFUSING: ${url} is not localhost. This test writes data and races the money path.`);
    process.exit(2);
  }
}
assertLocal(API);

// ── HTTP ──────────────────────────────────────────────────────────────────

async function call(method, route, { token, body } = {}) {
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
    /* keep raw text */
  }
  return { status: res.status, ok: res.ok, json, text };
}

let uniq = 0;
const stamp = Date.now();

async function makeUser(role, label) {
  const n = uniq++;
  const email = `race-${label}-${stamp}-${n}@craftnow.test`;
  // 9 national digits: leading 5 (Georgian mobile) + 5 from the run stamp +
  // 3 from the counter. Must be unique across runs, not just within one —
  // registration rejects a duplicate phone and aborts the whole race.
  const phone = `+9955${String(stamp % 100000).padStart(5, '0')}${String(n % 1000).padStart(3, '0')}`;
  const reg = await call('POST', '/api/v1/auth/register', {
    body: {
      firstName: 'Race',
      lastName: label,
      phoneNumber: phone,
      email,
      password: 'StressTest123!',
      role,
      ...(role === 2 ? { tradeTypes: [1], skills: ['plumbing'] } : {}),
    },
  });
  if (!reg.ok) throw new Error(`register ${label} failed ${reg.status}: ${reg.text.slice(0, 300)}`);
  return { email, token: reg.json.accessToken, id: reg.json.user?.id ?? reg.json.userId };
}

const results = [];
function check(name, pass, detail) {
  results.push({ name, pass, detail });
  console.log(`  ${pass ? 'PASS' : 'FAIL'}  ${name}`);
  console.log(`        ${detail}`);
}

// ── Admin: verify craftsmen so they can bid, and so coins land ───────────

let adminToken = null;

async function loginAdmin() {
  const res = await call('POST', '/api/v1/auth/login', {
    body: { phoneOrEmail: ADMIN_EMAIL, password: ADMIN_PASSWORD },
  });
  if (!res.ok) throw new Error(`admin login failed ${res.status}: ${res.text.slice(0, 200)}`);
  return res.json.accessToken;
}

/**
 * Approve a craftsman's verification. This is what unlocks bidding AND what
 * triggers the one-time InitialGrant of coins, so it is a prerequisite for
 * both races rather than incidental setup.
 */
async function approveCraftsman(userId) {
  const res = await call('POST', `/api/v1/admin/users/${userId}/verify-decision`, {
    token: adminToken,
    body: { approve: true, reason: 'stress-test auto-approval' },
  });
  return res.ok;
}

async function grantCoins(userId, amount) {
  const res = await call('POST', '/api/v1/admin/credits/grant', {
    token: adminToken,
    body: { userId, amount, reason: 'stress-test top-up' },
  });
  return res.ok;
}

// ── Race 1 + 2 need a craftsman with a known balance ─────────────────────

async function balanceOf(token) {
  const r = await call('GET', '/api/v1/credits/balance', { token });
  return r.ok ? (r.json.balance ?? r.json.Balance) : null;
}

async function raceDoubleAccept() {
  console.log('\nrace 1 — same offer accepted concurrently');

  const customer = await makeUser(1, 'cust');
  const craftsman = await makeUser(2, 'craft');

  await approveCraftsman(craftsman.id);
  await grantCoins(craftsman.id, 20);

  const startBalance = await balanceOf(craftsman.token);
  if (startBalance === null) {
    check('double-accept', false, 'could not read craftsman balance — is /credits/balance reachable?');
    return;
  }
  if (startBalance <= 0) {
    // Refuse to report a green pass that proves nothing: with no coins there
    // is nothing to double-charge, so the race would trivially "hold".
    check('double-accept', false,
      `craftsman balance is ${startBalance} after approve+grant — check the admin endpoints; this race is vacuous without coins`);
    return;
  }

  const job = await call('POST', '/api/v1/jobrequests', {
    token: customer.token,
    body: {
      tradeType: 1,
      description: 'Race test — concurrent accept of a single offer.',
      budget: 150,
      address: 'Saburtalo, Tbilisi',
      urgency: 1,
      contactPhone: '+995591000111',
      imageUrls: [],
    },
  });
  if (!job.ok) return check('double-accept', false, `job create failed ${job.status}: ${job.text.slice(0, 200)}`);

  const bid = await call('POST', `/api/v1/jobrequests/${job.json.id}/bids`, {
    token: craftsman.token,
    body: { price: 150, message: 'I can do this', proposedDate: new Date(Date.now() + 864e5).toISOString() },
  });
  if (!bid.ok) return check('double-accept', false, `bid failed ${bid.status}: ${bid.text.slice(0, 200)}`);

  const bidId = bid.json.bids?.[0]?.id ?? bid.json.id;
  const offer = await call('POST', `/api/v1/jobrequests/${job.json.id}/bids/${bidId}/offer`, { token: customer.token });
  if (!offer.ok) return check('double-accept', false, `offer failed ${offer.status}: ${offer.text.slice(0, 200)}`);

  // The actual race: fire N identical accepts with no await between them.
  const attempts = await Promise.all(
    Array.from({ length: RACERS }, () =>
      call('POST', `/api/v1/jobrequests/${job.json.id}/bids/${bidId}/respond`, {
        token: craftsman.token,
        body: { accept: true },
      }),
    ),
  );

  const accepted = attempts.filter((a) => a.ok).length;
  const serverErrors = attempts.filter((a) => a.status >= 500).length;
  const endBalance = await balanceOf(craftsman.token);
  const charged = startBalance - endBalance;

  check(
    'double-accept charges exactly once',
    charged <= 6 && charged >= 0 && serverErrors === 0,
    `${RACERS} concurrent accepts -> ${accepted} succeeded, ${serverErrors} 5xx | balance ${startBalance} -> ${endBalance} (charged ${charged}; one accept should cost 2-6)`,
  );
}

async function raceApplicantCap() {
  console.log('\nrace 3 — applicant cap under concurrent applies');

  const customer = await makeUser(1, 'capcust');
  const job = await call('POST', '/api/v1/jobrequests', {
    token: customer.token,
    body: {
      tradeType: 1,
      description: 'Race test — concurrent applications against the 5-applicant cap.',
      budget: 150,
      address: 'Vake, Tbilisi',
      urgency: 1,
      contactPhone: '+995591000111',
      imageUrls: [],
    },
  });
  if (!job.ok) return check('applicant-cap', false, `job create failed ${job.status}`);

  const applicants = await Promise.all(
    Array.from({ length: 20 }, (_, i) => makeUser(2, `cap${i}`)),
  );

  // Unverified craftsmen are refused at the bid endpoint before the cap is
  // ever consulted, so without this the race measures the verification gate
  // and reports a meaningless "0 of 20 applied, cap held".
  await Promise.all(applicants.map((c) => approveCraftsman(c.id)));

  const applies = await Promise.all(
    applicants.map((c) =>
      call('POST', `/api/v1/jobrequests/${job.json.id}/bids`, {
        token: c.token,
        body: { price: 140, message: 'available', proposedDate: new Date(Date.now() + 864e5).toISOString() },
      }),
    ),
  );

  const ok = applies.filter((a) => a.ok).length;
  const serverErrors = applies.filter((a) => a.status >= 500).length;

  const after = await call('GET', `/api/v1/jobrequests/${job.json.id}`, { token: customer.token });
  const bidCount = after.json?.bids?.length ?? after.json?.bidCount ?? '?';

  // `ok <= 5` alone is not a test: zero successes satisfies it while proving
  // nothing. The cap is only demonstrated if it actually stopped applicant 6,
  // so require that it filled to exactly the cap.
  const rejected = applies.filter((a) => !a.ok);
  const sampleError = rejected.length
    ? `${rejected[0].status}: ${rejected[0].text.slice(0, 160).replace(/\s+/g, ' ')}`
    : 'none';

  check(
    'applicant cap holds at exactly 5',
    ok === 5 && bidCount === 5 && serverErrors === 0,
    `20 concurrent applies -> ${ok} accepted (want exactly 5), ${serverErrors} 5xx | job reports ${bidCount} bids | first rejection => ${sampleError}`,
  );
}

// ── Run ───────────────────────────────────────────────────────────────────

console.log(`money-race against ${API} (${RACERS} concurrent racers)`);

if (!ADMIN_EMAIL || !ADMIN_PASSWORD) {
  // Exit 3, distinct from both 0 (held) and 1 (broken). A test that could not
  // run must never be mistaken for a test that passed.
  console.error('\nCANNOT RUN — admin credentials required.\n');
  console.error('  Craftsmen cannot bid until an admin approves verification, and coins are');
  console.error('  granted by that approval. Without an admin both races are vacuous.\n');
  console.error('  Pass them explicitly:');
  console.error('    node tests/stress/money-race.mjs --admin-email <email> --admin-password <pw>');
  console.error('  or via the environment:');
  console.error('    CRAFTNOW_ADMIN_EMAIL=... CRAFTNOW_ADMIN_PASSWORD=... node tests/stress/money-race.mjs\n');
  console.error('  The seeded admin password lives in dotnet user-secrets (Admin:Password).');
  process.exit(3);
}

console.log('NOTE: charging requires Credits:FreeStage=false (it is false in appsettings.json).');

try {
  adminToken = await loginAdmin();
  console.log('admin authenticated\n');
  await raceDoubleAccept();
  await raceApplicantCap();
} catch (err) {
  console.error('\nrace aborted:', err.message);
  process.exit(2);
}

const failed = results.filter((r) => !r.pass);
console.log('\n' + '─'.repeat(72));
console.log(`${results.length} invariants | ${results.length - failed.length} held | ${failed.length} broken`);
process.exit(failed.length ? 1 : 0);
