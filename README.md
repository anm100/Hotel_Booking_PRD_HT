# Hotel Booking Platform

Focused hotel booking platform with clean layered backend and React frontend.

## Stack
- Backend: ASP.NET Core Web API (`net7.0`), EF Core, PostgreSQL, JWT auth, Swagger
- Frontend: React + Vite + TypeScript + React Router + i18n (EN/HE RTL)
- Tests: xUnit integration tests (backend), Vitest (frontend)

> Note: requested ASP.NET 8 plan is implemented with `.NET 7` because this environment ships `.NET SDK 7.0.306`.

## Monorepo Layout
- `HotelHm/booking-service`
- `HotelHm/web-app`

## Architecture
```mermaid
flowchart LR
  Browser["Browser (React + Vite)"] --> API["Booking Service API"]
  API --> Auth["JWT Auth Middleware"]
  API --> Service["Booking Application Services"]
  Service --> DB[(PostgreSQL)]
  Service --> Audit["AuditLog writes"]
```

## Core Assumptions
- Single hotel: `Grand Hotel`
- Static pricing: `$100/night`
- Room types: `Standard`, `Deluxe`, `Suite`
- Availability: no overlapping confirmed bookings
- Mock auth users:
  - `admin / admin123`
  - `agent / agent123`

## API Endpoints
- `POST /api/auth/login`
- `GET /api/rooms/availability?checkin=YYYY-MM-DD&checkout=YYYY-MM-DD&roomType=Standard|Deluxe|Suite`
- `POST /api/bookings`
- `GET /api/bookings/{id}`
- `PUT /api/bookings/{id}`
- `DELETE /api/bookings/{id}` (soft cancel)
- `GET /api/guests/{id}/bookings`

Swagger UI: `http://localhost:5120/swagger`

## Local Setup

### 1) Start PostgreSQL
Example Docker command:
```bash
docker run --name hotel-postgres -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=bookingdb -p 5432:5432 -d postgres:15
```

### 2) Backend Setup
```bash
cd HotelHm/booking-service
dotnet restore BookingService.sln --configfile NuGet.config
dotnet build BookingService.sln
```

Run API:
```bash
cd /HotelHm/booking-service/src/BookingService.Api
dotnet run
```

### 3) Frontend Setup
```bash
cd /HotelHm/web-app
npm install
npm run dev
```

Frontend default URL: `http://localhost:5173`

If API runs on a different host/port, set:
```bash
export VITE_API_BASE_URL=http://localhost:5120
```

## Database Migrations
Migration files:
- `/HotelHm/booking-service/src/BookingService.Infrastructure/Persistence/Migrations`

Generated SQL script:
- `/HotelHm/booking-service/scripts/initial_migration.sql`

Apply migration automatically on API startup (`Migrate()` for relational providers).

## Tests & Coverage
Backend:
```bash
cd /HotelHm/booking-service
# Run tests with coverage (excludes auto-generated migrations)
dotnet test BookingService.sln --settings coverlet.runsettings --collect:"XPlat Code Coverage"

# Generate HTML coverage report
dotnet tool install -g dotnet-reportgenerator-globaltool --version 5.1.26
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
open coveragereport/index.html
```
Coverage output example:
- `/HotelHm/booking-service/tests/BookingService.Tests/TestResults/*/coverage.cobertura.xml`
- Line Coverage: **97.8%** (408/417 lines)
- Branch Coverage: **81.6%** (49/60 branches)
- Total Tests: **59** (all passing)

Frontend:
```bash
cd /HotelHm/web-app
npm test
npm run build
```

## Tradeoffs
- EF validation is implemented with DTO data annotations + service-level domain checks (instead of FluentValidation package) for speed and minimal moving parts.
- Delete behavior is implemented as booking cancellation to preserve history and audit trail.
- Test depth is focused on critical path as scoped.
