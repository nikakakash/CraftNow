---
name: verify-build
description: "Run backend tests + frontend build, report pass/fail summary."
---

# Verify Build

Run both checks and report a concise summary.

## Steps

1. **Backend tests:**
   ```bash
   dotnet test tests/CraftNow.API.Tests --verbosity minimal
   ```
   Capture: total passed, failed, skipped counts.

2. **Frontend build:**
   ```bash
   cd src/web && npm run build
   ```
   Capture: "Compiled successfully" or list of TypeScript/build errors.

3. **Report:**
   - Backend: X/Y passed, Z failed
   - Frontend: clean / N errors (list first 5 if any)
   - Overall: PASS or FAIL
