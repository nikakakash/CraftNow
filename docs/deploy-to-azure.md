# CraftNow — Cloud Deployment Plan

## Architecture

| Component | Service | Region/Tier | Est. Cost |
|-----------|---------|-------------|-----------|
| Frontend | Vercel (free tier) | Edge CDN | $0 |
| API | Azure Container Apps | Poland Central, 0.5 vCPU / 1GB | ~$15-25/mo |
| Database | Azure PostgreSQL Flexible | Poland Central, Burstable B1ms | ~$13/mo |
| File Storage | **Cloudflare R2** (S3-compatible) + custom domain | Global, 10 GB free tier, zero egress | ~$0 |
| Container Registry | Azure Container Registry | Poland Central, Basic | ~$5/mo |
| DNS / CDN / DDoS | Cloudflare (free tier) | Global | $0 |
| **Total** | | | **~$33-43/mo** |

> File storage is host-agnostic: it runs on Cloudflare R2 regardless of where the
> API is hosted (Azure, Hetzner, etc.), so the storage setup below applies to any path.

---

## Prerequisites (manual, one-time)

1. **Azure account** — [portal.azure.com](https://portal.azure.com) ($200 free credit for 30 days + 12mo free tier)
2. **Azure CLI** — `winget install Microsoft.AzureCLI`, then `az login`
3. **Domain** — `craftnow.ge` (acquired via domenebi.ge); nameservers pointed at Cloudflare
4. **Cloudflare account** — free; for DNS, CDN proxy, and **R2 object storage**
5. **Vercel account** — free, connect GitHub repo, root directory = `src/web`

---

## Phase 1: File Storage — Cloudflare R2 (already implemented)

File storage runs on **Cloudflare R2** (S3-compatible) via `R2FileStorage`
(`src/CraftNow.API/Infrastructure/Storage/`). The code is done, unit-tested, and
live-verified against `cdn.craftnow.ge` — deployment only needs configuration.

### 1a. One-time Cloudflare setup (dashboard)
1. **Create bucket** `craftnow-uploads` (location: Eastern Europe / EEUR).
2. **Custom domain** — attach `cdn.craftnow.ge` to the bucket
   (R2 → bucket → Settings → Custom Domains). Requires `craftnow.ge` on Cloudflare.
   Do **not** attach the apex `craftnow.ge` — that would hijack the root domain.
3. **API token** — Manage R2 API Tokens → Create **Account** API token,
   permission Object Read & Write, scoped to `craftnow-uploads`. Save the
   Access Key ID + Secret Access Key (the secret is shown only once).

### 1b. Production configuration (env vars / secrets)
```env
FileStorage__Provider=R2
FileStorage__R2__AccessKeyId=<token access key id>
FileStorage__R2__SecretAccessKey=<token secret>
# Keep the AWS SDK R2-compatible (avoids checksum 400s on upload):
AWS_REQUEST_CHECKSUM_CALCULATION=when_required
AWS_RESPONSE_CHECKSUM_VALIDATION=when_required
```
The non-secret values (`AccountId`, `Bucket`, `PublicBaseUrl=https://cdn.craftnow.ge`)
already ship in `appsettings.json`. Full reference: `docs/env-vars.md`.

> Cost: R2's free tier covers 10 GB storage plus Class A/B operations, and egress
> is always free — effectively $0 at launch scale.

---

## Phase 2: Azure Infrastructure Setup

Run these Azure CLI commands after `az login`:

### 2a. Resource Group
```bash
RESOURCE_GROUP="craftnow-prod"
LOCATION="polandcentral"
az group create --name $RESOURCE_GROUP --location $LOCATION
```

### 2b. Container Registry (ACR)
```bash
az acr create \
  --resource-group craftnow-prod \
  --name craftnowacr \
  --sku Basic \
  --admin-enabled true

# Save these for GitHub secrets
az acr credential show --name craftnowacr
```

### 2c. PostgreSQL Flexible Server
```bash
az postgres flexible-server create \
  --resource-group craftnow-prod \
  --name craftnow-pg \
  --location polandcentral \
  --admin-user craftnow_admin \
  --admin-password "<generate-with-openssl-rand-hex-32>" \
  --sku-name Standard_B1ms \
  --tier Burstable \
  --storage-size 32 \
  --version 16 \
  --public-access 0.0.0.0-255.255.255.255

az postgres flexible-server db create \
  --resource-group craftnow-prod \
  --server-name craftnow-pg \
  --database-name craftnow
```
Connection string: `Host=craftnow-pg.postgres.database.azure.com;Port=5432;Database=craftnow;Username=craftnow_admin;Password=<password>;Ssl Mode=Require;`

### 2d. File Storage — Cloudflare R2 (no Azure resource)

File storage does **not** use Azure — it runs on Cloudflare R2 (see Phase 1).
Skip Azure Blob/CDN entirely; just ensure the `FileStorage__R2__*` and
`AWS_*_CHECKSUM_*` env vars are set on the Container App. Public URL is
`https://cdn.craftnow.ge`.

### 2e. Container Apps
```bash
az containerapp env create \
  --resource-group craftnow-prod \
  --name craftnow-env \
  --location polandcentral

az containerapp create \
  --resource-group craftnow-prod \
  --name craftnow-api \
  --environment craftnow-env \
  --registry-server craftnowacr.azurecr.io \
  --registry-username craftnowacr \
  --registry-password "<acr-password>" \
  --image craftnowacr.azurecr.io/craftnow-api:latest \
  --target-port 8080 \
  --ingress external \
  --min-replicas 1 \
  --max-replicas 3 \
  --cpu 0.5 \
  --memory 1.0Gi
```

Then set all env vars and secrets via `az containerapp update` and `az containerapp secret set`.

### 2f. Service Principal for GitHub Actions
```bash
az ad sp create-for-rbac \
  --name "craftnow-github-deploy" \
  --role contributor \
  --scopes /subscriptions/<sub-id>/resourceGroups/craftnow-prod
```

---

## Phase 3: GitHub Actions CD Workflow

**File (new):** `.github/workflows/cd.yml`

Triggers on push to `main`:
1. Run backend tests (gate)
2. Run frontend build (gate)
3. Build API Docker image → push to ACR (tagged by commit SHA)
4. Deploy to Azure Container Apps
5. Health check verification (poll `/healthz` for 2 minutes)

GitHub Secrets needed: `ACR_USERNAME`, `ACR_PASSWORD`, `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`
GitHub Variables needed: `ACR_LOGIN_SERVER`, `API_FQDN`

---

## Phase 4: Vercel Frontend

1. Import GitHub repo in Vercel dashboard
2. Root directory: `src/web`, framework: Next.js
3. Set env var: `NEXT_PUBLIC_API_URL` = `https://api.<domain>/api/v1`
4. Update `src/web/next.config.ts` (if not already):
   - Add `cdn.craftnow.ge` to `images.remotePatterns`
   - Add `cdn.craftnow.ge` to the CSP `img-src` directive

---

## Phase 5: Cloudflare DNS

| Type  | Name  | Content | Proxy |
|-------|-------|---------|-------|
| CNAME | `@`   | `cname.vercel-dns.com` | DNS only (grey) |
| CNAME | `www` | `cname.vercel-dns.com` | DNS only (grey) |
| CNAME | `api` | `<container-apps-fqdn>` | Proxied (orange) |

- SSL/TLS: Full (strict)
- Cache bypass for `api.*` routes

---

## Phase 6: Verification

```bash
# API health
curl https://api.<domain>/healthz
curl https://api.<domain>/readyz

# Frontend
curl -I https://<domain>

# File upload (after auth)
curl -X POST https://api.<domain>/api/v1/files/upload \
  -H "Authorization: Bearer <token>" \
  -F "file=@test.jpg" -F "type=profiles"

# SignalR
curl -X POST https://api.<domain>/hubs/chat/negotiate \
  -H "Authorization: Bearer <token>"
```
