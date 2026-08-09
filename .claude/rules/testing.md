---
globs: ["tests/**"]
description: "xUnit test conventions and helpers"
---

# Testing Conventions

## Stack
xUnit + FluentAssertions + Moq + EF InMemory. Current count: 577 tests, all green.

## Run
```bash
dotnet test tests/CraftNow.API.Tests
```

## Naming
`MethodName_Scenario_ExpectedResult`
Example: `RegisterAsync_JwtIncludesSecurityStampClaim`, `UpdateBookingStatusAsync_CompletedToCancelled_ReturnsInvalidOperation`

## Test Helpers
- `TestDbContextFactory.Create()` -- fresh InMemory DbContext per test
- `TestDataSeeder.*` -- pre-built users / bookings / jobs / reviews
- `ControllerTestHelper.SetUserClaims()` -- stamps HttpContext.User onto a controller
- `Validation/DataAnnotationsRunner` -- runs `[Validate]` attributes against DTOs for boundary testing
- `TestDoubles.NoOpCreditService()` -- mock credit service (defaults `IsJobUnlockedAsync` to true)
- DTO validation tests declare their own local `Validate()` helper that calls `Validator.TryValidateObject` (see `Validation/RegisterRequestValidationTests.cs`). There is **no** shared `DataAnnotationsRunner` -- this file used to claim one; it never existed.
- Hostile-input boundary cases live in `Validation/HostileInputValidationTests.cs` and mirror `tests/payloads/hostile-strings.json`, which the live-API seeder also consumes. Add a payload to that JSON and cover it in both places. See `docs/stress-test.md`.

## InMemory Limitations
`ExecuteUpdateAsync`, raw SQL, `FromSqlRaw`/`ExecuteSqlRaw` require a relational provider and throw at test time. Services that use them need either:
- A code path that works with `SaveChanges` for testing, or
- A separate Testcontainers-Postgres integration test

## Coverage Requirements
Every backend change must be accompanied by matching test updates:
- New service methods -> add tests
- Changed signatures/fields -> fix existing tests
- New DTO validation -> add boundary tests
- New controller endpoint -> happy-path + auth-failure tests
- New state-machine transition -> allowed + rejected cases
