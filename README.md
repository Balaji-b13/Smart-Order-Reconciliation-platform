# Smart Order Reconciliation Platform

A production-grade full-stack platform that imports orders from multiple commerce channels, detects inconsistencies, and surfaces them through an operational dashboard.

---

## Quick Start

```bash
git clone <repo>
cd smart-order-reconciliation

docker compose up --build
```

| Service   | URL                                   |
|-----------|---------------------------------------|
| Frontend  | http://localhost:80                   |
| API       | http://localhost:5000                 |
| Swagger   | http://localhost:5000/swagger         |
| DB        | localhost:5432 (smartrecon / smartrecon123) |

---

## Recommended First-Run Flow

1. Open **http://localhost:80**
2. Navigate to **Sync Center** → click **Sync All Channels**
   - This imports ~20 carts from DummyJSON (Amazon) and ~20 products from FakeStore (Noon), and seeds 15 Merchant Website orders
   - The intentional ID overlap (1–15) across all three channels will create rich reconciliation data
3. Navigate to **Reconciliation Issues** → click **Run Reconciliation**
   - The engine detects: Duplicates, Amount Mismatches, Status Mismatches, Missing Orders
4. Explore **Dashboard**, **Analytics**, **Integration Health**

---

## Architecture

```
Browser (React + Vite)
        │  HTTP/proxy
        ▼
   nginx (port 80)
        │  /api → proxy_pass
        ▼
  ASP.NET Core 8 (port 5000)
  ├── Controllers (thin, no logic)
  ├── Service Layer (business logic)
  ├── Repository Pattern (data access)
  └── EF Core + Migrations
        │
        ▼
  PostgreSQL 16 (port 5432)
        
  External APIs (with Polly retry + circuit breaker):
  ├── DummyJSON  → Amazon channel
  └── FakeStore  → Noon channel
```

---

## Tech Stack

| Layer      | Technology                           |
|------------|--------------------------------------|
| Frontend   | React 18, TypeScript, Vite, Tailwind CSS, React Query, Chart.js |
| Backend    | ASP.NET Core 8, EF Core 8, AutoMapper, Polly |
| Database   | PostgreSQL 16                        |
| Infra      | Docker, Docker Compose, nginx        |

---

## Project Structure

```
.
├── backend/
│   ├── SmartRecon.sln
│   ├── src/
│   │   ├── SmartRecon.API/          # Controllers, Middleware, Program.cs
│   │   ├── SmartRecon.Application/  # DTOs, Interfaces, Services (incl. Reconciliation Engine)
│   │   ├── SmartRecon.Domain/       # Entities, Enums (pure C#, no dependencies)
│   │   └── SmartRecon.Infrastructure/ # EF DbContext, Repositories, External API Clients
│   ├── tests/
│   │   └── SmartRecon.Tests/        # xUnit tests with Moq + FluentAssertions
│   └── Dockerfile
├── frontend/
│   ├── src/
│   │   ├── pages/                   # Dashboard, Orders, Issues, Analytics, Sync, Health
│   │   ├── components/              # Layout, MetricCard, StatusBadge, Loading/Empty/Error states
│   │   ├── services/api.ts          # Typed Axios wrapper for all endpoints
│   │   └── types/index.ts           # TypeScript interfaces matching backend DTOs
│   ├── nginx.conf
│   └── Dockerfile
├── docker-compose.yml
├── .env.example
├── README.md
├── ARCHITECTURE.md
├── ENGINEERING_DECISIONS.md
└── API_DOCUMENTATION.md
```

---

## Reconciliation Engine Logic

The engine runs cross-channel analysis on all stored orders:

| Issue Type       | Detection Rule                                                                    |
|------------------|-----------------------------------------------------------------------------------|
| **Duplicate**    | Same `ExternalOrderId` exists in 2+ channels                                     |
| **Amount Mismatch** | Same `ExternalOrderId`, different `Amount` across channels                   |
| **Status Mismatch** | Same `ExternalOrderId`, different `Status` across channels                   |
| **Missing**      | `ExternalOrderId` in Channel A is absent from Channel B (pairwise comparison)    |

The engine is idempotent — it clears previous results before each run to avoid issue accumulation.

---

## Running Tests

```bash
cd backend
dotnet test tests/SmartRecon.Tests/SmartRecon.Tests.csproj
```

---

## Environment Variables

See [.env.example](.env.example) and [ENGINEERING_DECISIONS.md](ENGINEERING_DECISIONS.md) for full details.
