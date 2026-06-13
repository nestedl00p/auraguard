# AuraGuard

> Know the storm before it hits.

AuraGuard is a weather-aware migraine companion app. It combines hyperlocal weather data
(barometric pressure trends, humidity, temperature swings, storms, pollen, air quality)
with each user's personal migraine history to produce a simple 0-100 migraine risk score,
early-warning alerts, and plain-language insights.

AuraGuard is a wellness and tracking tool. It does not provide medical advice, diagnosis,
or treatment.

## Repository layout

| Path | Description |
| --- | --- |
| `backend/` | .NET 8 Web API, EF Core + PostgreSQL, Hangfire jobs, Redis caching |
| `mobile/` | Expo (React Native + TypeScript) app |
| `docker-compose.yml` | Local PostgreSQL 16 + Redis 7 |

## Getting started

### Prerequisites

- .NET 8 SDK
- Node.js 20+
- Docker Desktop

### 1. Start infrastructure

```bash
docker compose up -d
```

### 2. Run the backend

```bash
cd backend/src/AuraGuard.Api
dotnet run
```

The API applies EF Core migrations automatically on startup in Development.
Swagger UI: http://localhost:5210/swagger. Hangfire dashboard: http://localhost:5210/hangfire.

Configuration lives in `appsettings.Development.json`. Set a weather provider key via:

```bash
dotnet user-secrets set "Weather:ApiKey" "<your-tomorrow.io-key>"
```

Without a key, the backend falls back to a deterministic fake weather provider so the
full stack works offline during development.

### 3. Run the mobile app

```bash
cd mobile
npm install
npm start
```

Set the API base URL in `mobile/.env` (see `mobile/.env.example`).

## Tests

```bash
dotnet test backend/AuraGuard.sln
```

## Architecture overview

- **Risk engine**: a pure, versioned, rules-based calculator (`RiskScoreCalculator`)
  converts a weather window into a 0-100 score with human-readable factors.
- **Weather pipeline**: Hangfire polls the weather provider hourly per active ~0.1 degree
  grid cell, stores observed + 72h forecast snapshots, recomputes user risk scores, and
  evaluates alert rules (threshold, quiet hours, max per day).
- **Snapshot-on-log**: logging a migraine automatically attaches the nearest-in-time
  weather snapshot for the user's home location.
