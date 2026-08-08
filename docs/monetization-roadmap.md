# CraftNow Monetization Roadmap

> **Last verified against code: 2026-08-08.** Everything in the "How it works
> today" section below was read out of `CreditService.cs`, `JobRequestService.cs`,
> `BookingService.cs`, `ReferralService.cs`, and `appsettings.json` — not from
> memory. If you change coin pricing, update this file in the same commit.

## Where we actually are

**Pre-launch.** Zero customers, zero craftsmen, zero completed jobs. The product
is built and deployed; supply acquisition has not started.

The coin system is **on** (`Credits:FreeStage = false`), but coins **cannot be
bought** — `Payments:Provider = NoOp`. So today coins enter the system only via
the signup grant, referrals, and admin grants. Nothing charges a real card yet.

---

## How it works today

### The flow

```
Customer posts a job
        ↓
Up to 5 craftsmen apply          ← FREE. Applying costs nothing.
  (JobRequests:MaxApplicants = 5)
        ↓
Customer picks one and sends them an offer
        ↓
Craftsman ACCEPTS the offer      ← COINS CHARGED HERE. Contact details revealed.
        ↓
Job → InProgress, all other bids → Rejected
```

Direct bookings work the same way: the craftsman is charged when they accept
(`BookingService.cs:152` → `ChargeBookingAcceptAsync`).

**The craftsman only pays when a client has already chosen them.** They never pay
to browse, to see a job, or to apply. This is the core of the model and the thing
that differentiates it from pay-per-lead platforms (Thumbtack, Bark, Checkatrade),
where tradesmen pay for contacts that frequently go nowhere.

### What it costs — value-scaled by job budget

`CreditService.CalculateUnlockCost(budget)`:

| Job budget | Coins charged on accept |
|-----------|------------------------|
| No stated budget, or under ₾100 | 2 |
| ₾100–299 | 3 |
| ₾300–799 | 4 |
| ₾800+ | 6 |

Direct bookings carry no budget, so they fall in the base tier (2 coins).
In free stage every tier returns 0.

**The cost is served per job.** `JobRequestDto.AcceptCost` carries what accepting
*that* job would charge the viewing craftsman (0 for anyone who already has
access). The UI labels the accept button and runs its affordability check off that
field — never a global flat number.

`CreditBalanceDto` additionally publishes `BaseAcceptCost` (the cheapest accept —
every direct booking, and any job under ₾100) and `MaxAcceptCost` (top tier), both
derived from the tier table above. They exist so the coins explainer can state a
live "2–6 coins" range, and so the bookings tab knows the flat booking price.

> **Why there is no `Credits:OfferAcceptCost` setting.** There used to be, fixed at
> 4, and it was what the client displayed and balance-checked against while the
> server charged the tier. A craftsman with 3 coins accepting an ₾80 job (real cost
> 2) failed the client-side check and got a "buy coins" wall instead of a job they
> could afford; an ₾800 job advertised 4 and charged 6. The config key is gone —
> accept cost is derived from `CalculateUnlockCost` and nothing else. Retune the
> tiers there and every surface follows.

### How coins enter a balance

| Source | Amount | Where |
|--------|--------|-------|
| Signup grant | `Credits:InitialGrant` = **7 coins**, one-time, idempotent | Granted when an admin **approves verification** (`AdminController.cs:341`), not at registration |
| Referral reward | **10 coins** to the referrer when their code is redeemed | `ReferralService.cs:18` (`DefaultReward`) |
| Admin grant | Arbitrary, audited | `AdminGrantCreditsAsync` |
| Purchase | Coin packs — see below | Blocked until `Payments:Provider = Flitt` |

7 coins covers **3 accepted jobs at the base tier**, or 1 large one. A new
verified craftsman can win real work before spending a lari.

### Coin packs (built, not purchasable yet)

| Pack | Coins | Price | Per coin | Base-tier jobs |
|------|-------|-------|----------|----------------|
| Starter | 15 | ₾20 | ₾1.33 | ~7 |
| Standard | 45 | ₾55 | ₾1.22 | ~22 |
| Pro | 100 | ₾110 | ₾1.10 | 50 |

**Effective cost per won job: ₾2.20–₾8.00**, depending on tier and pack. On a
₾150 job that's roughly **2–3% of job value** — far below any commission
marketplace, which is deliberate: in a cash-dominant market we cannot capture the
transaction, so the price has to be low enough that paying it is easier than
evading it.

### The free-stage kill switch

`Credits:FreeStage = true` makes the entire coin system dormant: every accept
costs 0, every job reads as unlocked, and the frontend hides balance chips and
purchase UI. It is a one-variable rollback if monetization turns out to be
strangling supply at launch. Keep it that way.

---

## Roadmap

### Stage A — Launch (now)

Coins live, purchase disabled. Craftsmen run entirely on granted coins.

**Purpose:** get the mechanic in front of real users and watch whether accepting
an offer at a coin cost changes behavior — *before* money is involved. This is
free shadow pricing, and it only works pre-revenue. Use it.

**Watch:**

| Signal | Why it matters |
|--------|---------------|
| Offers sent → offers accepted | If craftsmen decline offers, the coin cost is a friction point |
| Coins spent per craftsman in first 30 days | Tells you whether 7 is too generous or too thin |
| How many hit zero balance | These are your first paying customers — or your first churn |
| Applications per job (cap is 5) | If jobs never fill 5 slots, supply is the bottleneck, not monetization |

**Exit when:** craftsmen are running out of coins and asking how to buy more.
That question *is* the product-market-fit signal for this model.

### Stage B — Turn on purchases

Set `Payments__Provider=Flitt` with live merchant credentials. See
`docs/runbook.md` §8 and `docs/env-vars.md`.

**Prerequisites:**
- [ ] Flitt merchant contract approved; live MerchantId + Payment Key issued
- [ ] Sandbox purchase tested end-to-end on production (callback credits balance,
      `/payments/result` shows success)
- [ ] Refund path exercised once (Terms §9 "Coins & Lead Access")
- [ ] Enough job volume that a purchased coin has somewhere to go — a craftsman
      who buys coins and finds no jobs churns permanently

**Not gated on a user-count target.** With zero users, targets like "150
craftsmen" are fiction. The real gate is the behavioral signal above.

### Stage C — Subscriptions

Monthly plans bundling coins plus perks, positioned as a *discount on coins*
rather than a new cost. Only worth building once there is recurring coin spend to
discount.

Sketch (not built, prices provisional — re-derive from real Stage B data):

| Tier | Price/mo | Coins | Perks |
|------|---------|-------|-------|
| Free | ₾0 | — | Basic listing |
| Plus | ₾29 | 30 | Verified badge priority in search |
| Pro | ₾59 | 70 | Priority placement, analytics, "Pro" badge |
| Business | ₾99 | 130 | All Pro + homepage feature + dedicated support |

**Requires building:** `Subscription` entity, plan config, recurring billing,
failed-payment grace, downgrade/cancel with proration, admin management.

---

## Implementation status

| Component | Status | Notes |
|-----------|--------|-------|
| Coin entities (Balance, Transaction, Purchase, JobUnlock) | ✅ Built | Full audit trail |
| Charge-on-accept (offers + direct bookings) | ✅ Built | Serializable tx + `[ConcurrencyCheck]`, idempotent |
| Value-scaled cost tiers | ✅ Built | `CalculateUnlockCost` |
| Signup grant (7 coins) | ✅ Built | On verification approval, idempotent |
| Referral rewards (10 coins) | ✅ Built | `ReferralService` |
| Applicant cap (5/job) | ✅ Built | `JobRequests:MaxApplicants` |
| Coin packs | ✅ Built | Config-driven in `appsettings.json` |
| Free-stage kill switch | ✅ Built | `Credits:FreeStage` |
| Flitt gateway | ✅ Built | Signature verified constant-time; **inactive** (`NoOp`) |
| Frontend: balance, purchase modal, credits tab | ✅ Built | |
| Per-job accept cost on the DTO | ✅ Built | `JobRequestDto.AcceptCost`; flat `Credits:OfferAcceptCost` deleted |
| Legacy `UnlockJobAsync` / pay-per-lead path | 🗑️ Vestigial | Superseded by charge-on-accept; `CreditsController.cs:88` documents this |
| Free monthly unlocks counter | ❌ Not built | Only needed if supply churns on coin cost |
| Subscriptions + recurring billing | ❌ Not built | Stage C |
| Craftsman analytics dashboard | ❌ Not built | Stage C |

---

## Risks

**Craftsmen refuse to accept offers once coins are involved.**
Mitigation: 7-coin signup grant means the first ~3 wins are free; `FreeStage`
flips everything off in one variable if it goes badly.

**Off-platform leakage — they meet once through CraftNow, then transact
directly forever.**
This is the structural risk of the model and there is no payment capture to
prevent it. What works against it: reputation only accrues on-platform, repeat
bookings are lower-friction than re-negotiating by phone, and the cost per won
job is low enough that evasion isn't worth the effort. Monitor by watching
whether craftsmen with many completed jobs stop accepting new offers.

**Coins purchased with nowhere to spend them.**
Do not enable Stage B until job volume is real. A craftsman who buys ₾55 of
coins and finds three stale jobs never comes back.

**Competitor offers a free alternative.**
The moat is verification + reviews + Georgian-first UX, not price. Coins fund
the verification and support that make the moat real.

---

## Decision log

| Date | Decision | Rationale |
|------|----------|-----------|
| 2026-05 | Start with everything free (`FreeStage = true`) | Need supply before monetization |
| 2026-05 | Coins before subscriptions | Usage-based is easier to justify than recurring |
| 2026-05 | Two payment providers | Redundancy for the Georgian market |
| 2026-07 | Flitt chosen as the go-live gateway | BOG iPay / TBC Pay kept as dormant `IPaymentGateway` implementations |
| ~2026-07 | **Charge on accept, not on unlock** | A craftsman paying for a lead that goes nowhere is the #1 complaint about pay-per-lead platforms. Charging only when a client has already chosen them aligns cost with value and makes the price defensible |
| ~2026-07 | Cap applicants at 5 per job | Keeps leads competitive rather than a race to the bottom; clients aren't flooded |
| ~2026-07 | `FreeStage = false` at launch | Shadow-price the mechanic with granted coins while purchases are still off |
| 2026-08-08 | Doc rewritten to match code | The previous version documented a pay-per-lead model with different pack prices that the code no longer implements |
