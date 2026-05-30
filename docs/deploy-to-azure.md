# CraftNow — Cloud Deployment Plan

## Architecture

| Component | Service | Region/Tier | Est. Cost |
|-----------|---------|-------------|-----------|
| Frontend | Vercel (free tier) | Edge CDN | $0 |
| API | Azure Container Apps | Poland Central, 0.5 vCPU / 1GB | ~$15-25/mo |
| Database | Azure PostgreSQL Flexible | Poland Central, Burstable B1ms | ~$13/mo |
| File Storage | Azure Blob Storage + CDN | Poland Central, Standard LRS | ~$1-5/mo |
| Container Registry | Azure Container Registry | Poland Central, Basic | ~$5/mo |
| DNS / CDN / DDoS | Cloudflare (free tier) | Global | $0 |
| **Total** | | | **~$35-50/mo** |

---

## Prerequisites (manual, one-time)

1. **Azure account** — [portal.azure.com](https://portal.azure.com) ($200 free credit for 30 days + 12mo free tier)
2. **Azure CLI** — `winget install Microsoft.AzureCLI`, then `az login`
3. **Domain** — register `craftnow.ge` via NIC.ge or an alternative (.com/.app) via any registrar
4. **Cloudflare account** — free, for DNS and CDN proxy
5. **Vercel account** — free, connect GitHub repo, root directory = `src/web`

---

## Phase 1: Implement Azure Blob Storage (code change)

### 1a. Add NuGet package
**File:** `src/CraftNow.API/CraftNow.API.csproj`
```xml
<PackageReference Include="Azure.Storage.Blobs" Version="12.24.0" />
```
Then: `dotnet restore`

### 1b. Implement AzureBlobFileStorage
**File:** `src/CraftNow.API/Infrastructure/Storage/AzureBlobFileStorage.cs`
- Replace the stub (currently throws `NotImplementedException`)
- Use `BlobServiceClient` + `BlobContainerClient` from the NuGet package
- `SaveAsync`: upload to `{folder}/{guid}{ext}`, set `ContentType` header, return `{PublicBaseUrl}/{folder}/{guid}{ext}`
- `DeleteAsync`: `blobClient.DeleteIfExistsAsync()`
- DI wiring in `FileStorageServiceCollectionExtensions.cs` already handles config — no changes needed

### 1c. Add unit tests
**File (new):** `tests/CraftNow.API.Tests/Infrastructure/AzureBlobFileStorageTests.cs`
- Constructor validation (missing config throws)
- URL pattern correctness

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

### 2d. Blob Storage + CDN
```bash
az storage account create \
  --resource-group craftnow-prod \
  --name craftnowstorage \
  --location polandcentral \
  --sku Standard_LRS \
  --kind StorageV2 \
  --allow-blob-public-access true

az storage container create \
  --account-name craftnowstorage \
  --name craftnow-uploads \
  --public-access blob

az cdn profile create \
  --resource-group craftnow-prod \
  --name craftnow-cdn \
  --sku Standard_Microsoft

az cdn endpoint create \
  --resource-group craftnow-prod \
  --profile-name craftnow-cdn \
  --name craftnow-uploads \
  --origin craftnowstorage.blob.core.windows.net \
  --origin-host-header craftnowstorage.blob.core.windows.net \
  --enable-compression true \
  --content-types-to-compress "image/jpeg" "image/png" "image/webp" "image/gif"
```
CDN URL: `https://craftnow-uploads.azureedge.net`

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
4. Update `src/web/next.config.ts`:
   - Add Azure Blob/CDN domains to `images.remotePatterns`
   - Add same to CSP `img-src` directive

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
