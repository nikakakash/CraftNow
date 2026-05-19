#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_DIR="$(dirname "$SCRIPT_DIR")"
COMPOSE_FILE="$PROJECT_DIR/docker-compose.prod.yml"
ENV_FILE="$PROJECT_DIR/.env.production"

cd "$PROJECT_DIR"

if [ ! -f "$ENV_FILE" ]; then
    echo "ERROR: .env.production not found. Copy .env.production.example and fill in values."
    exit 1
fi

echo "==> Pulling latest code..."
git pull

echo "==> Building containers..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" build

echo "==> Starting services..."
docker compose -f "$COMPOSE_FILE" --env-file "$ENV_FILE" up -d

echo "==> Waiting for API to be ready..."
for i in $(seq 1 30); do
    if docker compose -f "$COMPOSE_FILE" exec -T api wget -qO- http://127.0.0.1:8080/healthz > /dev/null 2>&1; then
        echo "    API is healthy."
        break
    fi
    if [ "$i" -eq 30 ]; then
        echo "ERROR: API did not become healthy within 30 seconds."
        docker compose -f "$COMPOSE_FILE" logs api --tail=50
        exit 1
    fi
    sleep 1
done

# Migrations run automatically on API startup (SeedRolesAndAdminAsync → MigrateAsync).
# No manual migration step needed.

echo "==> Deployment complete."
echo "    Health:  curl https://yourdomain.com/healthz"
echo "    Ready:   curl https://yourdomain.com/readyz"
echo "    Frontend: https://yourdomain.com"
