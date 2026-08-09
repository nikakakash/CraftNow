# CraftNow — Stress Testing

> **Last run: 2026-08-09** against local Docker Postgres + local API + local web.
> Everything below was produced by running the scripts in `tests/stress/`, not
> from reading code. Re-run them before believing any of it.

Three tracks, all runnable from a cold checkout with no paid tooling and no npm
dependencies:

| Track | Script | What it proves |
|---|---|---|
| Adversarial input | `tests/stress/seed-hostile.mjs` | Hostile payloads are rejected cleanly or stored inertly — never a 5xx |
| Horizontal overflow | `tests/stress/check-overflow.mjs` | No page scrolls sideways, at any width, in any language, carrying worst-case content |
| Money & auth concurrency | `tests/stress/money-race.mjs`, `auth-churn.mjs` | Coins can't be double-charged and sessions survive concurrent refresh |

There is deliberately **no k6 and no Playwright**. Both would mean a download or
a `package.json` under `tests/`; the browser sweep drives the Chrome you already
have through a ~150-line hand-rolled CDP client (`tests/stress/lib/cdp.mjs`).

---

## How to run

### Prerequisites

```bash
docker compose up -d                       # Postgres
dotnet run --project src/CraftNow.API      # API on :5000
cd src/web && npm run dev                  # web on :3000
```

Chrome must be installed (any recent version). If it is somewhere unusual, set
`CHROME_PATH`.

### Windows / Git Bash gotcha

MSYS rewrites any argument that looks like a Unix path, so `--pages /jobs`
silently becomes `--pages 'C:/Program Files/Git/jobs'` and the sweep navigates
to an invalid URL. **Prefix every invocation that passes a route with
`MSYS_NO_PATHCONV=1`**, or run it from PowerShell where the problem does not
exist. The no-argument form is unaffected.

### The three runs

```bash
# 1. Seed hostile data. Exit 0 = every payload matched its contract.
node tests/stress/seed-hostile.mjs

# 2. Sweep for horizontal overflow (full matrix takes ~10 min).
MSYS_NO_PATHCONV=1 node tests/stress/check-overflow.mjs

#    Narrow it while iterating on a fix:
MSYS_NO_PATHCONV=1 node tests/stress/check-overflow.mjs --pages /jobs --widths 375 --langs ka
#    Save PNGs of every failure:
MSYS_NO_PATHCONV=1 node tests/stress/check-overflow.mjs --shots ./overflow-shots

# 3. Concurrency.
node tests/stress/auth-churn.mjs
CRAFTNOW_ADMIN_EMAIL=... CRAFTNOW_ADMIN_PASSWORD=... node tests/stress/money-race.mjs
```

**All three refuse to run against anything but localhost.** They create junk
users and jobs and deliberately race the money path — pointing them at Railway
would pollute real data and load a shared-tier box. The guard is a hostname
check, not a warning.

### Why `money-race` needs admin credentials

A craftsman cannot bid until an admin approves their verification, and the
7-coin `Credits:InitialGrant` is issued *by that approval*
(`AdminController.cs:341`), not at registration. Without an admin the script
would create craftsmen who cannot bid and have no coins, and both races would
"pass" by doing nothing.

So it exits **3** — distinct from 0 (invariants held) and 1 (invariants broken)
— when credentials are absent. A test that could not run must never be mistaken
for a test that passed. The seeded admin password lives in
`dotnet user-secrets` under `Admin:Password`.

---

## Payload corpus

`tests/payloads/hostile-strings.json` — 39 payloads, one source of truth shared
by the live seeder and the xUnit boundary tests
(`tests/CraftNow.API.Tests/Validation/HostileInputValidationTests.cs`).

Entries carry either a literal `value` or a `repeat` + `count` generator, so the
file stays readable rather than holding 2000 literal characters. Non-printing
characters are written as `\u` escapes on purpose — raw ones get mangled by
editors and make diffs unreadable.

Each payload declares a contract:

| `expect` | Meaning |
|---|---|
| `reject` | DTO validation must produce an error — a 4xx |
| `accept` | Must validate cleanly (boundary / at-limit cases) |
| `accept-and-wrap` | Must be stored and rendered, and must not break layout |
| `accept-inert` | Must be stored and rendered as literal text, never executed |

A 5xx is always a failure: it means the input got far enough to crash something
instead of being refused.

**The interesting half is what we deliberately accept.** XSS and SQL payloads
are `accept-inert`, not `reject`: React escapes on render and EF parameterises
on write, so blocking them at the DTO would be security theatre that breaks
anyone legitimately writing about code or quoting a price with a `$`. Likewise
a 2000-character unbroken token stays legal — the fix for that belongs in CSS,
and `CreateJobRequest_UnbrokenMaxLengthDescription_IsValid` exists specifically
to stop someone "fixing" the layout bug by banning the input.

To add a payload: append to the JSON. Both consumers pick it up.

---

## Findings — 2026-08-09

Seeder: **39/39 payloads matched contract** after the fixes below (31/39 before).
Overflow sweep: **195/195 checks clean** after the fixes below.

| # | Finding | Severity | Status |
|---|---|---|---|
| 1 | Expanded job description could not wrap, scrolling the whole `/jobs` document by **+16,260px** | High | **Fixed** |
| 2 | Dashboard row collapse rule was scoped to a sibling component; Bookings/Orders tabs kept a 390px-minimum grid on phones | High | **Fixed** |
| 3 | `ContactPhone` had no format validation at all — 7 malformed shapes stored | High | **Fixed** |
| 4 | A NUL byte in a description produced a **500** instead of a 400 | Medium | **Fixed** |
| 5 | Concurrent refresh from two browser tabs can yield a spurious 401 | Low | **Accepted** |

### 1 — `/jobs` expanded description overflow (the reported bug)

`JobsPageClient.tsx:255` rendered the description with `whitespace-pre-wrap` and
no `overflow-wrap`. `MaxLength(2000)` caps how many characters arrive but never
requires any of them to be spaces, so a 2000-character unbroken token is a legal
payload that cannot wrap. It escaped `GlassCard`, and with no page-level
`overflow-x` guard the whole document scrolled.

Measured before the fix, at 375px: `scrollWidth` **16635** vs `clientWidth` 375.
At 1440px: 16691 vs 1432.

Collapsed cards measured clean — they use `truncate`. **The bug only exists in
the expanded state**, which is why a load-only sweep gives a false all-clear.
`check-overflow.mjs` now declares interactive states per route (`INTERACTIONS`)
and measures those too.

Fixed by `.ugc-text` (see `.claude/rules/frontend.md`) plus `overflow-x: clip`
on `html, body` as a last-resort guard. `clip` and not `hidden`, because
`overflow: hidden` on the root silently kills `position: sticky` on descendants,
which the navbar depends on.

> **Diagnostic note worth keeping.** The offending `<p>` never shows up in a
> `getBoundingClientRect()`-based offender scan: overflowing text paints outside
> its border box without expanding it, so `rect.right` looks innocent and only
> `scrollWidth` betrays it. A rect-only probe reports absolutely-positioned
> drawers as the culprit and sends you to the wrong file. The probe now
> distinguishes `BOX` from `TEXT` overflow and ignores elements that clip
> themselves (`truncate` always reports `scrollWidth > clientWidth` and is
> working as intended).

### 2 — Dashboard row collapse silently absent on two tabs

`BookingRow` and `JobRequestRow` share the `.dash-job-row` / `.dash-job-rail`
classes, but the `@media (max-width: 720px)` rule defining them lived in a
`<style>` block inside `JobRequestRow.tsx`. A rule injected by a component only
exists while that component is mounted — and `CraftsmanOrdersTab` and
`CustomerBookingsTab` render **only** `BookingRow`. On those tabs the desktop
grid (`160px + 1fr + 230px` = 390px minimum) survived onto 375px and 320px
phones.

Fixed by moving the rule into `globals.css`, where it cannot depend on render
order.

### 3 — `ContactPhone` accepted anything 20 characters long

`CreateJobRequestDto.ContactPhone` carried only `[MaxLength(20)]`;
`CreateBookingRequest.ContactPhone` used `[Phone]`, which is nearly as
permissive. Every client prepends `+995` and caps input at nine digits, but that
is browser-side only. Posted directly, the API stored all of these:

`+99559100000` · `+9955910000000` · `995591000000` · `+7591000000` ·
`+995ABCDEFGHI` · `+995 591 00 00 00` · `+995٥٩١٠٠٠٠٠٠`

That last one is the nastiest: `char.IsDigit()` returns **true** for Arabic-Indic
digits, so any "is it all digits" check passes a number nobody can dial.

**This is a monetization bug, not a hygiene one.** That phone number is exactly
what a craftsman spends 2–6 coins to unlock on accept. A malformed one means
coins spent on a lead that cannot be called — the single worst experience the
coin model can produce, and the one most likely to end in a refund request.

Fixed with `GeorgianPhoneAttribute` (`+995` + exactly nine ASCII digits),
applied to both DTOs.

### 4 — NUL byte produced a 500

A `U+0000` in a description passed DTO validation, reached EF, and Npgsql threw
on the way to a Postgres `text` column, which cannot store a NUL at all. The
caller got a bare `500 "An unexpected error occurred"` for a plainly bad request
— and a 5xx here is indistinguishable from a real outage in logs and alerting.

Fixed with `NoControlCharactersAttribute` on description, address, message and
review-comment fields. It permits `\t`, `\r` and `\n` so multi-line text still
works, and deliberately does **not** touch RTL overrides, zero-width spaces or
combining marks — those are legitimate Unicode that Postgres stores fine, and
banning them would break Georgian and Russian text.

### 5 — Cross-tab refresh race (accepted, not fixed)

`auth-churn.mjs` fires N parallel refreshes with the same token. Result: no 5xx,
never zero successes in a round, session alive at the end. But not all concurrent
replays inside the 60s grace window get reissued — some return 401.

Not fixed, because the web client already single-flights refreshes
(`lib/api.ts:192`, `refreshInFlight` singleton, documented as preventing exactly
this race), so one tab cannot hit it. Two tabs sharing `localStorage` can: both
see a 401, both refresh with the same stored token, one gets 401 and re-prompts
for login.

Cost of fixing (a cross-tab Web Locks / BroadcastChannel mutex, or loosening the
server-side grace check) exceeds the cost of the symptom — a spurious re-login in
a second tab. **Crucially, no session-wide revocation occurred**, which is the
outcome that would have been serious. Revisit if users report random logouts.

### Decision: `GlassCard` was left without `overflow-hidden`

The original plan called for it. Skipped deliberately: `GlassCard` wraps dozens
of call sites and `overflow-hidden` would clip any absolutely-positioned dropdown
or popover inside them. `.ugc-text` fixes the cause and the body-level
`overflow-x: clip` catches anything missed, so the extra containment buys little
and risks a subtle regression that no test would catch.

---

## Load & concurrency

### Status

| Scenario | Script | 2026-08-09 result |
|---|---|---|
| Concurrent refresh rotation | `auth-churn.mjs` | **Ran.** 5 rounds × 6 parallel: 0 × 5xx, session alive. See finding 5 |
| Double-accept charges once | `money-race.mjs` | **Not yet run** — needs admin credentials |
| Applicant cap under load | `money-race.mjs` | **Not yet run** — needs admin credentials |
| Sustained browse RPS | not built | Deferred — see below |

The money races are **written and wired but unexecuted**. Both need an admin to
approve verification first (see above). Run them with credentials and record the
numbers here.

### Why the money races matter more than an RPS number

`CreditService` charges inside an `IsolationLevel.Serializable` transaction with
a `[ConcurrencyCheck]` on `CreditBalance.Balance` (`CreditService.cs:136,488`).
That design is correct on paper and **has never been executed under contention**,
because the xUnit suite runs on EF InMemory, which has no transactions and no
isolation levels. `money-race.mjs` is the only thing that can exercise it.

A throughput baseline, by contrast, is close to meaningless pre-launch: with zero
users there is no load to model, and the numbers would be measured on a dev
laptop against a Railway shared tier. Worth building at Stage B
(`docs/monetization-roadmap.md`), not now.

### Rate-limiting caveat

`AddCraftNowRateLimits.cs:120` sets a global `PermitLimit = 200` fixed window,
with an `"exempt"` partition at `:109`. Development relaxes the auth policies
(100 vs 5) but the global limiter still applies. Any throughput test must
account for it or it will measure the rate limiter rather than the app.

---

## Viewport matrix

12 pages × 5 widths × 3 languages, plus declared interactive states = **195
checks, all clean** as of 2026-08-09. A craftsman detail page
(`/craftsmen/<id>`, which carries the bio and review-comment fixes) was swept
separately at 4 widths × 3 languages: **12 more checks, all clean**. 207 total.

Widths `320 / 375 / 768 / 1024 / 1440`; languages `ka / en / ru`; pages `/`,
`/discover`, `/jobs`, `/jobs/new`, `/services`, `/craftsmen`, `/messages`,
`/settings`, `/pricing`, `/faq`, `/about`, `/contact`.

`/craftsmen/<id>` is not in the default list because it needs a real id. Sweep
it explicitly:

```bash
MSYS_NO_PATHCONV=1 node tests/stress/check-overflow.mjs --pages "/craftsmen/<id>"
```

The check is mechanical — `documentElement.scrollWidth > clientWidth` — and
anything non-zero is a defect. Elements inside a legitimately scrollable
container are excluded: an admin table that scrolls inside its own
`overflow-x-auto` box is correct behaviour, not a bug.

**Run the seeder first.** A sweep over tidy demo data proves nothing; the point
is to measure pages carrying a 2000-character unbroken token and stacked
combining marks.

**Georgian is the sharp case.** Georgian glyphs run ~30% wider than Latin —
`globals.css` already special-cases `.job-row-title` for that reason, which is a
standing hint that other fixed-width elements share the exposure. Always sweep
`ka`, not just `en`.

### Known gap

The sweep runs **logged out**. Authenticated surfaces — `/dashboard` in both
roles, `/admin/*`, `/messages/[userId]` — are not covered, and `BookingRow`
(finding 2) lives behind that wall, so **its fix is verified by reading the CSS
rather than by measurement**. Treat finding 2 as fixed-but-unmeasured until this
gap is closed.

Adding a login step to `check-overflow.mjs` is the highest-value next
improvement to this harness: it would put the dashboard tabs, the admin tables
and the message thread under the same mechanical check as everything else.

---

## Known-accepted

| Item | Why it stands |
|---|---|
| Cross-tab refresh 401 | Single-flight guard covers the real client; cost of a cross-tab mutex exceeds the symptom. Finding 5 |
| `GlassCard` has no `overflow-hidden` | Would clip dropdowns across dozens of call sites; cause is already fixed |
| XSS / SQL payloads stored verbatim | React escapes, EF parameterises. Rejecting them would break legitimate text |
| RTL overrides, zero-width spaces, confusables accepted | Rendering and moderation concerns, not data-layer ones. Banning them breaks Georgian and Russian |
| No throughput baseline | Meaningless pre-launch; build at Stage B |

Security items that were already settled live in `docs/security-backlog.md` —
read that before treating anything here as new.
