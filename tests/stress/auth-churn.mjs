/**
 * Refresh-token rotation under concurrency.
 *
 * The auth contract has a sharp edge: replaying an already-rotated refresh
 * token inside the 60s grace window (Jwt:RefreshTokenGraceSeconds) is treated
 * as a dropped response and reissues a token, but *past* the window it is
 * treated as theft and revokes EVERY session for that user.
 *
 * That makes a concurrency bug here unusually expensive: if two in-flight
 * requests from one honest client both rotate, and the grace window fails to
 * cover it, a real user gets logged out everywhere. This test fires parallel
 * refreshes with the same token and asserts the user survives.
 *
 * LOCALHOST ONLY.
 *
 *   node tests/stress/auth-churn.mjs
 *   node tests/stress/auth-churn.mjs --parallel 6 --rounds 5
 */

const args = process.argv.slice(2);
const argv = (f, d) => {
  const i = args.indexOf(f);
  return i >= 0 ? args[i + 1] : d;
};

const API = argv('--api', 'http://localhost:5000');
const PARALLEL = Number(argv('--parallel', '6'));
const ROUNDS = Number(argv('--rounds', '5'));

if (!['localhost', '127.0.0.1', '::1'].includes(new URL(API).hostname)) {
  console.error(`REFUSING: ${API} is not localhost.`);
  process.exit(2);
}

async function call(method, route, { token, body } = {}) {
  const res = await fetch(`${API}${route}`, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await res.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { /* raw */ }
  return { status: res.status, ok: res.ok, json, text };
}

const stamp = Date.now();
const reg = await call('POST', '/api/v1/auth/register', {
  body: {
    firstName: 'Auth', lastName: 'Churn',
    phoneNumber: `+9955${String(80000000 + (stamp % 9999999)).slice(0, 8)}`,
    email: `auth-churn-${stamp}@craftnow.test`,
    password: 'StressTest123!',
    role: 1,
  },
});
if (!reg.ok) {
  console.error('register failed', reg.status, reg.text.slice(0, 300));
  process.exit(2);
}

let refreshToken = reg.json.refreshToken;
let accessToken = reg.json.accessToken;
const failures = [];

console.log(`auth-churn against ${API}: ${ROUNDS} rounds of ${PARALLEL} parallel refreshes\n`);

for (let round = 1; round <= ROUNDS; round++) {
  // Every request in a round deliberately sends the SAME token — this is the
  // dropped-response scenario the grace window exists for, not an attack.
  const attempts = await Promise.all(
    Array.from({ length: PARALLEL }, () =>
      call('POST', '/api/v1/auth/refresh', { body: { refreshToken } }),
    ),
  );

  const ok = attempts.filter((a) => a.ok);
  const unauthorized = attempts.filter((a) => a.status === 401).length;
  const serverErrors = attempts.filter((a) => a.status >= 500).length;

  if (ok.length === 0) {
    failures.push(`round ${round}: all ${PARALLEL} refreshes failed — session lost`);
    console.log(`  round ${round}: FAIL 0/${PARALLEL} ok, ${unauthorized} 401, ${serverErrors} 5xx`);
    break;
  }
  if (serverErrors > 0) failures.push(`round ${round}: ${serverErrors} server errors`);

  // Carry a token forward, as a real client would.
  //
  // Expect round 1 to be N/N (all replays inside the grace window reissue) and
  // later rounds to show mostly 401s. That is an artifact of this test, not a
  // defect: N concurrent rotations of one token mint N successors, only one of
  // which is the live chain head, and Promise.all returns them in call order
  // rather than completion order — so the one picked here is often already
  // superseded. The invariants that matter are the ones asserted below: no
  // 5xx, never zero successes in a round, and a working session at the end.
  refreshToken = ok[ok.length - 1].json.refreshToken;
  accessToken = ok[ok.length - 1].json.accessToken;

  console.log(`  round ${round}: ${ok.length}/${PARALLEL} ok, ${unauthorized} 401, ${serverErrors} 5xx`);
}

// The real assertion: after all that churn the session must still work.
// There is no /auth/me — any authenticated GET proves the access token is
// still honoured. /referrals/me is the cheapest one that requires auth.
const me = await call('GET', '/api/v1/referrals/me', { token: accessToken });
if (!me.ok) failures.push(`session dead after churn: authenticated GET returned ${me.status}`);

console.log('\n' + '─'.repeat(72));
if (failures.length) {
  console.log('BROKEN:');
  for (const f of failures) console.log('  ' + f);
} else {
  console.log(`session survived ${ROUNDS} rounds of ${PARALLEL}-way concurrent rotation`);
}
process.exit(failures.length ? 1 : 0);
