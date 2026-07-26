# CraftNow Deployment Guide — Hetzner VPS + Docker Compose

## What You Have vs What You Need

| Component | Current State | Needs for Production |
|-----------|--------------|---------------------|
| **Backend Dockerfile** | ✅ Exists (`src/CraftNow.API/Dockerfile`) | Ready |
| **Frontend Dockerfile** | ❌ Missing | Must create |
| **docker-compose.yml** | ⚠️ Dev only (just Postgres) | Must create production version |
| **Nginx config** | ❌ Missing | Must create (reverse proxy + SSL) |
| **Domain** | ❌ Not purchased | Buy `craftnow.ge` |
| **SSL certificates** | ❌ None | Free via Let's Encrypt + Certbot |
| **SMTP password** | ⚠️ Hardcoded in `appsettings.json` | Must move to env vars |
| **JWT key** | ❌ Not set (dev uses fallback) | Must generate secure key |
| **Admin seed password** | ❌ Not configured | Must set for first deploy |
| **EF migrations** | ✅ Exist | Run on first deploy |
| **Health checks** | ✅ `/healthz` + `/readyz` | Ready |
| **Production logging** | ✅ Serilog JSON to file + stdout | Ready |
| **Security headers** | ✅ Both backend + frontend | Ready |
| **Rate limiting** | ✅ Configured | Ready |

---

## Step-by-Step Deployment Plan

### Phase 1: Pre-Deployment Prep (do locally, before touching the server)

#### Step 1 — Buy domain
- Register `craftnow.ge` (or your preferred domain) from a Georgian registrar
- You'll configure DNS in Phase 3

#### Step 2 — Move SMTP secrets out of `appsettings.json`
The Brevo SMTP password is currently hardcoded at `appsettings.json:40`. This file is committed to git.

**Files to change:**
- `src/CraftNow.API/appsettings.json` — remove password, keep structure with empty values
- Production secrets go in `docker-compose.prod.yml` as environment variables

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

## Files to Create (Summary)

| File | Purpose |
|------|---------|
| `src/web/Dockerfile` | Frontend Docker image |
| `docker-compose.prod.yml` | Production orchestration (4 services) |
| `deploy/nginx/nginx.conf` | Reverse proxy + SSL + WebSocket |
| `.env.production.example` | Secret template (committed to git) |
| `deploy/deploy.sh` | One-command deploy script |

## Files to Modify

| File | Change |
|------|--------|
| `src/CraftNow.API/appsettings.json` | Remove hardcoded SMTP password |
| `src/web/next.config.ts` | Add API hostname to `images.remotePatterns` for production |

## Security Checklist Before Going Live

- [ ] SMTP password removed from `appsettings.json`
- [ ] `.env.production` has strong generated secrets
- [ ] JWT key is 64+ bytes of random
- [ ] PostgreSQL password is not `craftnow_dev_2024`
- [ ] SSH password auth disabled on server
- [ ] Hetzner firewall allows only 22/80/443
- [ ] SSL certificates installed and auto-renewing
- [ ] Admin password changed from initial seed
- [ ] Swagger disabled (automatic — only enabled in Development)
- [ ] Database backups configured and tested
