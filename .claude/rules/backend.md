---
globs: ["src/CraftNow.API/**"]
description: ".NET backend coding conventions"
---

# Backend Conventions

## Structure
- Controllers in `Controllers/V1/`, route pattern: `/api/v1/[controller]`
- Services implement interfaces (IXService -> XService), registered as Scoped in `AddCraftNowServices.cs`
- DTOs in `Models/DTOs/{Feature}/` -- separate Create/Update/Response DTOs per feature
- Enums in `Models/Enums/`

## Entity Changes
- Every entity change requires an EF migration: `cd src/CraftNow.API && dotnet ef migrations add [Name]`
- DateTime: `Npgsql.EnableLegacyTimestampBehavior` is set -- handles UTC/Unspecified. For DTOs crossing the wire, prefer `DateTimeOffset` over `DateTime`.
- File uploads: `POST /api/v1/files/upload?type=` saves to `wwwroot/uploads/{type}/`, returns full URL

## Data Access — ownership scoping
**There is no database-level backstop.** No Postgres RLS, no global query filters for
ownership (the `HasQueryFilter` calls in `ApplicationDbContext` are soft-delete only). A
query that forgets its user scoping returns every user's rows, and nothing will stop it.

So, for any query touching user-owned data (bookings, jobs, quotes, messages, payments,
notifications, credits), do one of:
- Scope in the `WHERE`: `.Where(x => x.UserId == userId)` — preferred, cheapest, no leak
  even by accident. See `MessageService.cs` for the pattern applied consistently.
- Or load, then check ownership explicitly and throw `UnauthorizedAccessException`.

Rules:
- **Never give a `viewerId`/`userId` parameter a default value.** If it can be omitted,
  eventually it will be. `GetBookingByIdAsync` shipped as `Guid? viewerId = null` and made
  the insecure call the shorter one to write.
- Return `null`/404 rather than 403 on "not yours" for read-by-id, so ids can't be probed
  for existence.
- Admin paths that legitimately read across users get their own explicitly-named method —
  don't add a "skip the check" flag to a normal one.
- Every new such method needs a test asserting a non-owner gets nothing.

Background: `docs/security-backlog.md` §1.

## State Machines
- Booking and JobRequest status transitions must go through `Infrastructure/StateMachines.cs` via `CanTransition()`. Never set status directly without checking.

## Test-Update Mandate
**After ANY backend change you MUST update `tests/CraftNow.API.Tests/` in the same change:**
- New service method -> add tests
- Changed signature/field -> fix existing tests
- New DTO validation -> add boundary tests
- New controller endpoint -> add happy-path + auth-failure tests
- New state-machine transition -> add allowed + rejected cases
- A red test suite is treated as a failing build. Never leave tests broken.

## API Error Handling
- Controllers return `ProblemDetails` for errors. Use `BadRequest()`, `NotFound()`, `Forbid()`.
- Services throw `InvalidOperationException` for business rule violations (caught by global handler).
- 5xx responses get a canned message -- backend `ProblemDetails` titles are filtered out from the user.
