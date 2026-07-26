# CraftNow Monetization Roadmap

## Overview

CraftNow follows a **three-phase monetization strategy**, progressing from fully free to a sustainable revenue model as the marketplace matures. Each phase has clear trigger metrics and a soft transition strategy to avoid losing supply (craftsmen) during monetization events.

```
Phase 1                    Phase 2                    Phase 3
FREE STAGE                 LEADS (PAY-PER-LEAD)       SUBSCRIPTIONS
─────────────────────────> ──────────────────────────> ─────────────────>

Goal: Build supply          Goal: First revenue         Goal: Predictable MRR
& demand                    from engaged craftsmen      + premium tiers

Config: FreeStage=true      Config: FreeStage=false     New: SubscriptionTier
All jobs open to all        Credit packs active         Monthly plans + perks
craftsmen                   Job unlock costs credits    Credit bundles included
```

---

## Phase 1 — Free Stage (Current)

### What It Is
Everything is free for both customers and craftsmen. No credit charges, no paywalls. Craftsmen see full job details (description, budget, address, contact phone, images) without spending credits.

### Why
- **Supply-side acquisition**: Craftsmen in Tbilisi are skeptical of new platforms. Zero cost removes the barrier to entry.
- **Demand generation**: Customers need to see enough craftsmen to trust the platform. Free craftsmen = more craftsmen listed = more customers.
- **Product-market fit**: We need real usage data before charging. Free usage reveals which features matter.

### Technical Implementation
- Config flag: `Credits:FreeStage = true` in `appsettings.json`
- All jobs visible to all authenticated craftsmen (no redaction)
- Credit infrastructure stays dormant (built, not charged)
- Frontend hides credit purchase UI and balance chips

### Success Metrics to Track
| Metric | Target Before Moving to Phase 2 |
|--------|--------------------------------|
| Registered craftsmen | 150+ |
| Registered customers | 500+ |
| Monthly active bookings | 100+ |
| Monthly job posts | 50+ |
| Average craftsman rating | 4.0+ (enough reviews to be meaningful) |
| Repeat customers | 20%+ booking again within 60 days |
| Geographic coverage | 5+ Tbilisi districts with active craftsmen |

### Duration
Estimated 3-6 months. Don't rush — premature monetization kills marketplaces.

---

## Phase 2 — Leads / Pay-Per-Lead (Credits System)

### What It Is
Craftsmen pay credits to unlock job details (contact info, full description, images, budget). Customers remain free. This is **usage-based monetization** — craftsmen pay only when they want a specific lead.

### Why Before Subscriptions
- **Value alignment**: Craftsmen pay only when they see value (a real job they want)
- **Lower commitment**: No monthly obligation reduces resistance
- **Natural adoption**: Active craftsmen who benefit most pay the most
- **Trust building**: Proves the platform delivers paying customers before asking for recurring commitment

### Credit Packs (Built, Ready to Activate)

| Pack | Credits | Price (GEL) | Per Credit | Target User |
|------|---------|------------|-----------|-------------|
| Starter | 5 | ₾15 | ₾3.00 | Casual craftsmen, testing the waters |
| Standard | 15 | ₾35 | ₾2.33 | Regular users, 2-3 jobs/week |
| Pro | 30 | ₾60 | ₾2.00 | High-volume craftsmen |

### Unlock Cost Formula (Built)

| Job Budget | Credits to Unlock | Rationale |
|-----------|-------------------|-----------|
| Under ₾100 | 1 credit | Small jobs, low barrier |
| ₾100-299 | 2 credits | Mid-range, standard |
| ₾300-799 | 3 credits | Larger jobs, higher value |
| ₾800+ | 5 credits | Premium jobs, highest value |

### Transition Strategy (Free → Paid)

**Critical**: This is the most dangerous moment for any marketplace. Plan for a soft landing:

1. **Pre-announce (4 weeks before)**
   - In-app banner: "CraftNow will introduce credit-based job unlocking on [date]. You'll receive 10 free credits to start."
   - Email campaign explaining the change and the value they've already received

2. **Welcome credits (launch day)**
   - Every registered craftsman gets **10 free credits** automatically via `AdminGrantCreditsAsync`
   - This gives 2-10 free job unlocks depending on budget tier

3. **Permanent free tier**
   - Give every craftsman **3 free unlocks per month** (implement `FreeMonthlyUnlocks` counter)
   - Low-volume craftsmen never feel "locked out"
   - Keeps supply numbers healthy for customer-facing search

4. **Shadow pricing (2 weeks before)**
   - Show "This job would cost 2 credits to unlock" on the UI **while still free**
   - Mental adjustment before money is involved

5. **Flip the switch**
   - Set `Credits:FreeStage = false` in production config
   - Run migration to grant 10 welcome credits to all existing craftsmen
   - Monitor churn rate daily for 2 weeks

### Revenue Projections (Conservative)

Assumptions: 150 craftsmen, 30% purchase credits monthly, average ₾35/purchase

| Scenario | Monthly Revenue |
|----------|----------------|
| Conservative (30% × ₾35) | ₾1,575 |
| Moderate (45% × ₾45) | ₾3,037 |
| Optimistic (60% × ₾50) | ₾4,500 |

### Payment Integration

**Flitt** is the go-live payment provider (code + go-live site requirements
done; merchant credentials needed). **BOG iPay** and **TBC Pay** remain in the
codebase as dormant alternatives (`IPaymentGateway` implementations selectable
via `Payments:Provider`).

Currently defaulting to the `NoOp` gateway (no real payments). Activate Flitt by:
1. Complete the Flitt merchant onboarding; obtain MerchantId + Payment Key.
2. Set the Flitt secrets as Railway variables (never in `appsettings.json`).
3. Set `Payments:Provider` to `Flitt`.
4. Point `Payments:Flitt:CallbackUrl` at `/api/v1/payments/webhook` and
   `Payments:Flitt:ResponseUrl` at `/payments/result` (see `docs/env-vars.md`).

---

## Phase 3 — Subscriptions

### What It Is
Monthly subscription plans that include credit bundles + premium perks. Credits still available as standalone packs for non-subscribers.

### Why After Leads
- By Phase 3, craftsmen already understand the credit value
- Subscriptions become a **discount on credits** (not a new cost)
- Predictable monthly revenue (MRR) enables business planning

### Proposed Tiers

| Tier | Price/Month | Credits Included | Per-Credit Savings | Perks |
|------|------------|-----------------|-------------------|-------|
| Free | ₾0 | 3 unlocks/month | — | Basic listing |
| Plus | ₾29 | 15 credits | 17% cheaper than Standard pack | Verified badge priority in search |
| Pro | ₾59 | 35 credits | 15% cheaper than bulk | Priority placement, analytics dashboard, "Pro" badge |
| Business | ₾99 | 60 credits | 18% cheaper than bulk | All Pro perks + featured listing on homepage + dedicated support |

### Additional Subscription Perks (Future)
- **Priority in search results**: Subscribers appear before non-subscribers
- **Analytics dashboard**: See profile views, search appearances, conversion rates
- **Pro/Business badge**: Visual trust signal on profile
- **Featured listing**: Homepage carousel placement (Business tier)
- **Reduced unlock costs**: Subscribers pay 1 credit less per unlock
- **Auto-bid templates**: Save and reuse bid templates (Pro+)
- **Extended profile**: More portfolio slots, video upload (Pro+)

### Trigger Metrics for Phase 3

| Metric | Target |
|--------|--------|
| Monthly credit revenue | ₾3,000+ (proves willingness to pay) |
| Active paying craftsmen | 50+ |
| Credit pack repeat purchases | 40%+ buy again within 30 days |
| Customer satisfaction (reviews) | 4.2+ average |

### Technical Requirements (Build When Ready)
- `Subscription` entity: tier, start date, renewal date, status
- `SubscriptionPlan` configuration: tier → credits, price, perks
- Recurring billing via payment gateway
- Grace period for failed payments (3-day retry)
- Downgrade/cancel flow with prorated refunds
- Admin panel: subscription management, override, cancel

---

## Revenue Model Summary

```
         Phase 1              Phase 2              Phase 3
Revenue: ₾0                  ₾1,500-4,500/mo      ₾5,000-15,000/mo
Source:  None                 Credit packs          Subscriptions + Packs
COGS:    Server (₾15/mo)     Server + Payment fees  Server + Fees + Support
         Domain              (~3-4% gateway fee)
```

---

## Risk Mitigation

### Risk: Craftsmen leave when credits activate
**Mitigation**: Free tier (3 unlocks/month), welcome credits, pre-announcement, shadow pricing

### Risk: Customers don't post enough jobs to justify credit spending
**Mitigation**: Don't activate Phase 2 until job volume target is met. Focus marketing on customer acquisition first.

### Risk: Competitors offer free alternative
**Mitigation**: CraftNow's moat is verified craftsmen + reviews + Georgian-first UX. Credits fund continued quality (verification, support). Communicate this.

### Risk: Payment gateway issues
**Mitigation**: Two providers pre-integrated (BOG + TBC). If one fails, switch to the other. NoOp fallback for "pay in person" mode.

### Risk: Subscription fatigue (Phase 3)
**Mitigation**: Subscriptions are always optional — credits remain available as standalone. Subscriptions are positioned as a discount, not a requirement.

---

## Implementation Status

| Component | Status | Notes |
|-----------|--------|-------|
| Credit entities (Balance, Transaction, Purchase, Unlock) | ✅ Built | Full schema with audit trail |
| Credit service (balance, unlock, purchase, admin grant) | ✅ Built | Idempotent, budget-tiered pricing |
| Credit packs (Starter/Standard/Pro) | ✅ Built | Hardcoded, easy to adjust |
| Job redaction (locked/unlocked DTOs) | ✅ Built | Description, budget, contact hidden when locked |
| Bid gate (must unlock before bidding) | ✅ Built | Enforced in CreateBidAsync |
| Payment gateway abstraction | ✅ Built | IPaymentGateway with BOG/TBC/NoOp |
| Frontend: unlock modal, purchase modal, credits tab | ✅ Built | Full editorial UI |
| Free stage config flag | ✅ Built | `Credits:FreeStage` in appsettings |
| Free monthly unlocks counter | ❌ Not built | Build for Phase 2 transition |
| Welcome credit migration | ❌ Not built | SQL script for Phase 2 launch |
| Subscription entities | ❌ Not built | Build for Phase 3 |
| Recurring billing | ❌ Not built | Build for Phase 3 |
| Analytics dashboard (craftsman-facing) | ❌ Not built | Build for Phase 3 |

---

## Decision Log

| Date | Decision | Rationale |
|------|----------|-----------|
| 2026-05 | Start with everything free | Need supply before monetization |
| 2026-05 | Credits before subscriptions | Usage-based is easier to justify than recurring |
| 2026-05 | Keep free tier permanently | Prevents supply loss, maintains marketplace health |
| 2026-05 | Two payment providers | Redundancy for Georgian market |
