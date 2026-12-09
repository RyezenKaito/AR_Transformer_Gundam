# AR Transformer Gundam — Docker & Cloud Backend

FastAPI + PostgreSQL 16 (JSONB) + WebSocket real-time backend packaged with Docker & Docker Compose.

## 1. Run with Docker (Production / Demo)
```powershell
cd Backend
docker compose up -d --build
```
- **Live Cloud Console:** http://localhost:8000
- **Interactive Swagger API Docs:** http://localhost:8000/docs
- **Healthcheck:** http://localhost:8000/health

In Unity Settings, use `http://127.0.0.1:8000` for this local backend. The client migrates the legacy `http://localhost:8000` preference to the cloud default. For two devices, configure both clients with the backend's reachable LAN/cloud address and distinct player IDs; `127.0.0.1` only reaches the current device.

## 2. Run in Dev Hot-Reload Mode (Live Code Updates)
```powershell
docker compose -f docker-compose.yml -f docker-compose.dev.yml up
```
Any edit to `app/main.py`, `app/db.py`, or `app/static/index.html` reloads automatically in ~1 second without rebuilding the Docker image.

## 3. Stop / Inspect Logs
```powershell
docker compose ps
docker compose logs -f api
docker compose down          # keeps PostgreSQL data in gundam_pgdata volume
```

## 4. Deploy to Cloud (Render / Railway / Fly.io)
This `Dockerfile` supports `PORT` and `DATABASE_URL` environment variables directly, so you can deploy it straight to Render, Railway, or Fly.io with a managed Cloud PostgreSQL database (Neon / Supabase / Render Postgres) without changing a single line of code.
