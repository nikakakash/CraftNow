# CraftNow — Manual Smoke Test Checklist

Golden-path walk-through. Expected duration: 15 minutes on a quiet
environment. Every item must pass before calling a deploy "live".

Test accounts you'll need, or create fresh for each run:

- Customer A (`customer-a@test.ge`, password `Test123!`)
- Craftsman B (`craftsman-b@test.ge`, password `Test123!`, trade = Plumber)
- Craftsman C (`craftsman-c@test.ge`, password `Test123!`, trade = Carpenter)
- Seeded admin (env-configured)

---

## 1. Auth

- [ ] `POST /api/v1/auth/register` with a fresh email → `200`, returns
      `accessToken` + `refreshToken` + `expiresInSeconds`.
- [ ] Refresh-token flow: after the access token expires, a subsequent
      authenticated API call automatically refreshes (check network tab:
      `/auth/refresh` 200, then original request retries 200).
- [ ] `POST /api/v1/auth/forgot-password` → 200 (inspect API logs — should
      contain the reset link). Clicking it lets you set a new password.
- [ ] `POST /api/v1/auth/logout` → the refresh token is rejected on the
      next refresh attempt.
- [ ] Banned users: ban Craftsman B from admin, then try an authenticated
      call from a still-valid JWT — within 30 s it returns 401.

## 2. Browse

- [ ] `/craftsmen` loads, pagination works (`page=2` returns different
      items).
- [ ] Trade filter (`?trade=1` for Plumber) returns only matching craftsmen.
- [ ] Search by name returns sensible results.
- [ ] Craftsman profile page renders: avatar, trades, reviews, portfolio.

## 3. Direct booking (Customer A → Craftsman B)

- [ ] Logged in as A, click "Book" on Craftsman B's page.
- [ ] Fill form (trade, description, photo upload, address, phone,
      preferred date), submit → success toast.
- [ ] Craftsman B sees the booking in `/dashboard` → Bookings.
- [ ] Craftsman B accepts → status changes to Accepted on both sides, **and
      B's coin balance drops by the base-tier cost** (direct bookings have no
      budget → 2 coins; 0 if `Credits:FreeStage` is true).
- [ ] Accepting the same booking twice does not double-charge.
- [ ] Customer A marks complete → status = Completed.
- [ ] Customer A submits a 5-star review with comment.

## 4. Job request → apply → offer → accept (Customer A → Craftsmen B, C)

The money step is the craftsman **accepting the client's offer** — not applying,
not bidding. Applying is free.

- [ ] Customer A posts a job via `/services/plumber/leaking-tap` or similar,
      with a budget set (the budget decides the coin cost — see
      `docs/monetization-roadmap.md`).
- [ ] Upload two photos, set address + preferred date, submit.
- [ ] **Long-description layout guard.** Post a job whose description is one
      unbroken 2000-character token (no spaces), open `/jobs`, and **click the
      card to expand it**. The page must not scroll horizontally — collapsed
      cards look fine either way, the bug only appears expanded. Repeat at a
      375px-wide window in Georgian. This shipped broken once; the fix is the
      `.ugc-text` class. Full harness: `docs/stress-test.md`.
- [ ] **Contact phone rejects junk.** Post a job with `contactPhone` of
      `+7591000000` via the API directly → 400. That number is what a craftsman
      spends coins to unlock.
- [ ] Both craftsmen see the job in `/jobs`.
- [ ] Craftsman B applies, then Craftsman C applies — **neither is charged coins**.
- [ ] Applicant cap: with `JobRequests:MaxApplicants = 5`, the 6th craftsman to
      apply gets a 400 "reached its limit of 5 applicants".
- [ ] Contact details / full description stay hidden from applicants until an
      offer is accepted.
- [ ] Customer A sends an offer to Craftsman B → B's bid = Offered, B is notified.
- [ ] Craftsman B **declines** a test offer → bid = Declined, **no coins charged**,
      customer can offer someone else.
- [ ] Customer A offers again; Craftsman B **accepts** →
      - coins deducted per the budget tier (2 / 3 / 4 / 6),
      - client contact details now visible to B,
      - Job = InProgress, B's bid = Accepted, C's bid = Rejected.
- [ ] Insufficient balance: drain B's coins (or use a fresh craftsman) and try to
      accept an offer → clear "Insufficient coins" error, **nothing mutated**
      (job still open, bid still Offered).
- [ ] Customer A marks complete → Job = Completed.
- [ ] Customer A leaves review on B.

## 5. Chat

- [ ] Customer A opens chat with Craftsman B → `/messages`.
- [ ] Open the same chat in an incognito window (still as A for a second
      device) — a message sent from either window appears live in the
      other within 1 second (validates SignalR multi-device fan-out).
- [ ] Craftsman B receives the message without page refresh.
- [ ] Unread badge on the navbar increments, decrements when the
      conversation is opened.
- [ ] `/api/v1/messages/send` is rate-limited: spamming > 30 msgs/min
      returns 429.

## 6. Favorites

- [ ] Customer A favorites Craftsman B from the browse page.
- [ ] `/favorites` shows B.
- [ ] Unfavoriting removes from the list.

## 7. Verification

- [ ] Craftsman B uploads an ID document in `/settings`.
- [ ] `/admin/verifications` shows a Pending item.
- [ ] Admin approves → Craftsman B sees a real-time SignalR message
      arrive + verified badge appears on the profile.
- [ ] Approval also grants the signup coin bonus (`Credits:InitialGrant`, 7 by
      default) — B's balance goes from 0 to 7. Approving twice does not
      double-grant.
- [ ] Admin denies a second upload with reason → reason shown in Settings.

## 8. Admin panel

- [ ] `/admin` dashboard stats load (users, bookings, jobs counts).
- [ ] `/admin/users?page=2` paginates server-side.
- [ ] Admin edits a user's ban status → `/admin/audit` shows a new
      `user.ban` row with TargetId + IP.
- [ ] Admin soft-deletes a job → the record is removed from listings but
      exists in DB with `IsDeleted = true`.
- [ ] Admin message to a banned user is delivered real-time.

## 9. Uploads

- [ ] Upload a valid JPG (<5 MB) → 200, returns URL.
- [ ] Upload a file with wrong magic bytes (JPG extension, PDF contents)
      → rejected with 400 explaining mismatch.
- [ ] Upload #21 in the same hour → 429 (rate-limited).
- [ ] Uploaded image no longer contains GPS/EXIF metadata
      (`exiftool <file>` shows nothing sensitive).

## 10. Error handling

- [ ] Visit a non-existent entity id (`/craftsmen/00000000-...`) → 404
      response body is RFC 7807 JSON with `traceId`, `requestId`, `status`.
- [ ] Force a 500 (e.g. `GET /api/v1/admin/users` as non-admin) → JSON
      `ProblemDetails` with a `traceId` that matches the API logs.

## 11. Performance sanity

- [ ] Open DevTools → Network. `/api/v1/craftsmen?page=1&pageSize=12`
      completes in < 300 ms on the prod DB.
- [ ] Chrome Lighthouse on the homepage: Performance > 85,
      Accessibility > 90.

## 12. Security sanity

- [ ] Response headers include `X-Content-Type-Options: nosniff`,
      `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`.
- [ ] HSTS header present over HTTPS in prod (`Strict-Transport-Security:
      max-age=31536000; includeSubDomains; preload`).
- [ ] CORS only allows the configured frontend origin — a request from
      a random origin is rejected.
- [ ] `/swagger` is not reachable in prod.

---

If any item fails → roll back, see `docs/runbook.md` §5 for migration
rollback and §10 for bouncing the API.
