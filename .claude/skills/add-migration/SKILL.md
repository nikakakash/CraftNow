---
name: add-migration
description: "Use when you change an EF Core entity — add, remove, or rename a field or entity, change a column type, or add a relationship — and need a database migration plus the matching test updates."
---

# Add EF Migration

Every entity change in `src/CraftNow.API/Models/Entities/` requires an EF migration **and** matching test updates in the same change (see `.claude/rules/backend.md` and `.claude/rules/testing.md`). A red test suite is a failing build.

## Before you start

Confirm the entity change is complete and compiles:

```bash
dotnet build src/CraftNow.API
```

Check the model conventions in `.claude/rules/backend.md`:
- DTOs crossing the wire prefer `DateTimeOffset` over `DateTime` (`Npgsql.EnableLegacyTimestampBehavior` is set).
- Postgres-native array columns use `List<int>` / `List<string>` (see `ApplicationUser.TradeIds`).

## Checklist (every item required)

1. **Create the migration** — name it in PascalCase describing the change:
   ```bash
   cd src/CraftNow.API && dotnet ef migrations add <DescriptiveName>
   ```

2. **Review the generated migration** in `src/CraftNow.API/Migrations/`. Read the `Up()` and `Down()`:
   - Is a `NOT NULL` column added to an existing table? It needs a `defaultValue` or a data backfill, or it will fail on a non-empty DB.
   - Is a rename emitted as drop+add (data loss) instead of `RenameColumn`? Fix it by hand if so.
   - Does `Down()` cleanly reverse `Up()`?

3. **Apply to the local dev DB** (Postgres from `docker compose up -d`):
   ```bash
   dotnet ef database update
   ```

4. **Update the tests — MANDATORY** (`.claude/rules/testing.md`). Match the change:
   - New field with validation → add boundary tests (DataAnnotationsRunner).
   - Changed signature/field → fix every existing test that constructs the entity/DTO.
   - New service method → add tests.
   - New state-machine transition → add allowed + rejected cases.
   - Update `TestDataSeeder` if the new field is required for seeded rows.

5. **Verify green** — the whole suite, not just new tests:
   ```bash
   dotnet test tests/CraftNow.API.Tests
   ```

## Common mistakes

- **Editing an already-applied/committed migration** instead of adding a new one. Only edit a migration you just generated and have not shipped.
- **Skipping tests** because "it's just a column." The test mandate has no size exemption — a red suite blocks the build.
- **`ExecuteUpdateAsync` / raw SQL in the touched service** — these throw under EF InMemory tests. Provide a `SaveChanges` path or a Testcontainers-Postgres integration test.
- Forgetting the `Down()` reversal — makes rollbacks unsafe.

## Verify

```bash
dotnet build src/CraftNow.API
dotnet test tests/CraftNow.API.Tests
```
