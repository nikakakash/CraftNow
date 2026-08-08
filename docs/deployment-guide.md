# CraftNow Deployment Guide — Self-Host on a VPS (alternative path)

> ## ⚠️ This is NOT how CraftNow is deployed.
>
> **Production runs on Railway.** For the live deployment path, read
> **`docs/deploy-to-railway.md`** (first-time setup) and
> **`docs/deployment-checklist.md`** (every deploy). Managed Postgres is Railway's,
> file storage is Cloudflare R2, email is Brevo, payments are Flitt.
>
> This document is kept as the **escape hatch**: what to do if Railway becomes too
> expensive, gets in the way, or you need to move to a VPS you control. The
> `docker-compose.prod.yml`, `deploy/nginx/nginx.conf`, and `deploy/deploy.sh`
> files in this repo exist for **this** path only — Railway does not use them.
>
> Hetzner is used below as a concrete example. Any VPS provider works.

## Prerequisites — what already exists in the repo

Everything in the "files to create" list from the original version of this guide
has since been written. Verified 2026-08-08:

| Component | State |
|-----------|-------|
| Backend Dockerfile (`src/CraftNow.API/Dockerfile`) | ✅ Exists |
| Frontend Dockerfile (`src/web/Dockerfile`) | ✅ Exists |
| `docker-compose.yml` (dev — Postgres only) | ✅ Exists |
| `docker-compose.prod.yml` (full stack) | ✅ Exists |
| Nginx config (`deploy/nginx/nginx.conf`) | ✅ Exists |
| Deploy script (`deploy/deploy.sh`) | ✅ Exists |
| EF migrations | ✅ Exist — applied automatically on API startup |
| Health checks `/healthz` + `/readyz` | ✅ Ready |
| Serilog JSON logging (file + stdout) | ✅ Ready |
| Security headers (backend + frontend) | ✅ Ready |
| Rate limiting | ✅ Ready |
| Secrets out of `appsettings.json` | ✅ Done — every secret slot in the tracked file is empty |

What you still need for a VPS deploy: a server, DNS pointed at it, TLS
certificates, and a `.env.production` filled with real secrets. Steps 8–16 below
cover those. Steps 1–7 are historical — those files already exist; read them
rather than recreating them.

---

## Step-by-Step Deployment Plan

### Phase 1: Pre-Deployment Prep — ✅ already done in the repo

Steps 1–7 are kept for context on *why* each file looks the way it does. The
files themselves all exist; don't recreate them.

#### Step 1 — Buy domain
- Register `craftnow.ge` (or your preferred domain) from a Georgian registrar
- You'll configure DNS in Phase 3

#### Step 2 — Keep SMTP secrets out of `appsettings.json` ✅ done
The tracked `appsettings.json` keeps the SMTP structure with **empty** values
(`Email:Smtp:Username` / `Password`). Production secrets are supplied as
environment variables. Never put a value back in the tracked file.

#### Step 3 — Create Frontend Dockerfile
**File to create:** `src/web/Dockerfile`

Next.js with `output: "standalone"` builds to `.next/standalone/server.js`. The Dockerfile needs:
- Node 20 Alpine base
- Multi-stage build (deps → build → runtime)
- Copy `.next/standalone` + `.next/static` + `public/`
- Run as non-root user
- Listen on port 3000
- `NEXT_PUBLIC_API_URL` baked in at build time (it's a compile-time env var)

#### Step 4 — Create production `docker-compose.prod.yml`
**File to create:** `docker-compose.prod.yml` (at project root)

Four services:
```
┌─────────────────────────────────────────────────────┐
│  nginx (:80, :443) → reverse proxy                  │
│    ├── /api/*        → api:8080                     │
│    ├── /hubs/*       → api:8080 (WebSocket upgrade) │
│    ├── /uploads/*    → api:8080 (static files)      │
│    └── /*            → web:3000 (Next.js)           │
│                                                     │
│  api (:8080)    — .NET 9 backend                    │
│  web (:3000)    — Next.js frontend                  │
│  db  (:5432)    — PostgreSQL 16                     │
└─────────────────────────────────────────────────────┘
```

Volumes:
- `db_data` — PostgreSQL persistence
- `uploads` — shared between `api` container and `nginx` (for serving uploaded files)
- `certs` — Let's Encrypt certificates
- `logs` — Serilog log files (14-day rolling)

#### Step 5 — Create Nginx config
**File to create:** `deploy/nginx/nginx.conf`

Key routing:
- SSL termination (Let's Encrypt certs)
- `/api/` → proxy to `api:8080`
- `/hubs/chat` → proxy to `api:8080` with WebSocket upgrade headers
- `/uploads/` → proxy to `api:8080` (or serve directly from shared volume)
- `/healthz`, `/readyz` → proxy to `api:8080`
- Everything else → proxy to `web:3000`
- Gzip compression, security headers, client_max_body_size 6M

#### Step 6 — Create `.env.production` template
**File to create:** `.env.production.example`

All secrets that `docker-compose.prod.yml` references:
```
# Database
POSTGRES_PASSWORD=<generate: openssl rand -hex 32>

# JWT
JWT_KEY=<generate: openssl rand -base64 64>

# Admin bootstrap (first deploy only)
ADMIN_EMAIL=craftnowteam@gmail.com
ADMIN_PASSWORD=<strong random password>
ADMIN_PHONE=+995XXXXXXXXX

# CORS
CORS_ORIGIN_1=https://craftnow.ge
CORS_ORIGIN_2=https://www.craftnow.ge

# Email (Brevo SMTP)
SMTP_HOST=smtp-relay.brevo.com
SMTP_PORT=587
SMTP_USERNAME=aac536001@smtp-brevo.com
SMTP_PASSWORD=<your brevo key>

# Frontend
NEXT_PUBLIC_API_URL=https://craftnow.ge/api/v1
NEXT_PUBLIC_SITE_URL=https://craftnow.ge
```

#### Step 7 — Create deploy script
**File to create:** `deploy/deploy.sh`

Simple SSH-based deployment:
1. SSH into server
2. `git pull` latest code
3. `docker compose -f docker-compose.prod.yml build`
4. `docker compose -f docker-compose.prod.yml up -d`
5. Run EF migrations (first deploy only): `docker compose exec api dotnet ef database update`
6. Health check: `curl https://craftnow.ge/healthz`

---

### Phase 2: Server Setup (one-time, on Hetzner)

#### Step 8 — Create Hetzner VPS
- Plan: **CX32** (4 vCPU, 8GB RAM, 80GB SSD) — €7.49/mo
- Location: **Helsinki** (closest to Tbilisi)
- OS: **Ubuntu 24.04 LTS**
- Enable **automated backups** (+€1.50/mo)
- Add your SSH public key during creation
- Enable Hetzner Firewall: allow ports 22 (SSH), 80 (HTTP), 443 (HTTPS)

#### Step 9 — Server initial setup
SSH into the server and:
1. Update system packages
2. Install Docker Engine + Docker Compose plugin
3. Create non-root deploy user
4. Configure UFW firewall (22, 80, 443)
5. Set up SSH key-only auth (disable password login)
6. Install Certbot for Let's Encrypt
7. Clone the CraftNow repo

#### Step 10 — Configure DNS
Point your domain to the Hetzner server IP:
```
A    craftnow.ge       → <server-ip>
A    www.craftnow.ge   → <server-ip>
```
Wait for DNS propagation (5-30 minutes).

#### Step 11 — Generate SSL certificates
Run Certbot standalone (before nginx starts):
```bash
certbot certonly --standalone -d craftnow.ge -d www.craftnow.ge
```
Certificates go to `/etc/letsencrypt/live/craftnow.ge/`. Mount this into the nginx container.

Set up auto-renewal cron: `0 3 * * * certbot renew --quiet && docker compose restart nginx`

---

### Phase 3: First Deploy

#### Step 12 — Create `.env.production` on server
Copy `.env.production.example`, fill in real values. This file NEVER enters git.

#### Step 13 — Build and start
```bash
docker compose -f docker-compose.prod.yml build
docker compose -f docker-compose.prod.yml up -d
```

#### Step 14 — Run database migrations
```bash
docker compose -f docker-compose.prod.yml exec api \
  dotnet ef database update --connection "Host=db;Port=5432;Database=craftnow;Username=craftnow;Password=$POSTGRES_PASSWORD"
```
This creates all tables, seeds roles (Customer, Craftsman, Admin), and creates the admin user.

#### Step 15 — Verify
```bash
curl https://craftnow.ge/healthz        # → Healthy
curl https://craftnow.ge/readyz         # → Healthy (DB connected)
curl https://craftnow.ge                # → Next.js homepage
curl https://craftnow.ge/api/v1/trades  # → JSON response
```

#### Step 16 — Login as admin
1. Go to `https://craftnow.ge/auth/login`
2. Login with `ADMIN_EMAIL` / `ADMIN_PASSWORD`
3. You'll be prompted to change password (MustChangePassword flag)
4. Remove `ADMIN_PASSWORD` from `.env.production` (no longer needed)

---

### Phase 4: Ongoing Operations

#### Subsequent deploys
```bash
ssh deploy@craftnow.ge
cd /opt/craftnow
git pull
docker compose -f docker-compose.prod.yml build
docker compose -f docker-compose.prod.yml up -d
```

#### Database backups
Add cron job for daily pg_dump:
```bash
0 4 * * * docker compose exec -T db pg_dump -U craftnow craftnow | gzip > /backups/craftnow-$(date +\%Y\%m\%d).sql.gz
```
Keep 30 days of backups. Hetzner automated backups provide an additional safety net (full server snapshots).

#### Monitoring
- Health checks: `/healthz` (liveness), `/readyz` (readiness)
- Logs: `docker compose logs -f api` or read from `logs/craftnow-*.log` inside the api container
- Disk usage: watch `uploads/` volume growth
- Hetzner console: CPU/RAM/bandwidth graphs built-in

#### Updating Next.js `NEXT_PUBLIC_API_URL`
This is a **build-time** env var. If you change the domain, you must rebuild the frontend image:
```bash
docker compose -f docker-compose.prod.yml build web
docker compose -f docker-compose.prod.yml up -d web
```

---

## Repo files this path depends on (all present)

| File | Purpose |
|------|---------|
| `src/web/Dockerfile` | Frontend Docker image |
| `src/CraftNow.API/Dockerfile` | Backend Docker image |
| `docker-compose.prod.yml` | Production orchestration |
| `deploy/nginx/nginx.conf` | Reverse proxy + SSL + WebSocket |
| `deploy/deploy.sh` | One-command deploy script |

Check before a VPS deploy: `src/web/next.config.ts` must list the API hostname in
`images.remotePatterns`, and R2's `cdn.craftnow.ge` if you keep R2 for storage
rather than the local-disk provider.

## Security Checklist Before Going Live

- [ ] No secret values in tracked `appsettings.json` (structure only, empty strings)
- [ ] `.env.production` has strong generated secrets
- [ ] JWT key is 64+ bytes of random
- [ ] PostgreSQL password is not `craftnow_dev_2024`
- [ ] SSH password auth disabled on server
- [ ] Hetzner firewall allows only 22/80/443
- [ ] SSL certificates installed and auto-renewing
- [ ] Admin password changed from initial seed
- [ ] Swagger disabled (automatic — only enabled in Development)
- [ ] Database backups configured and tested
