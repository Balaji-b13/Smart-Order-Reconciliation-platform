# Architecture Decision Record — Smart Order Reconciliation Platform

## System Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                         Docker Compose                          │
│                                                                 │
│  ┌──────────────┐     ┌──────────────────┐     ┌────────────┐  │
│  │   Frontend   │────▶│     Backend      │────▶│ PostgreSQL │  │
│  │  React/Vite  │     │ ASP.NET Core 8   │     │  Port 5432 │  │
│  │  nginx:80    │     │   Port 5000      │     └────────────┘  │
│  └──────────────┘     └──────────────────┘                     │
│         │                      │                               │
│         │ /api proxy           │ HTTP (Polly retry)            │
│         └──────────────────────┘                               │
│                                │                               │
└────────────────────────────────│───────────────────────────────┘
                                 │
                    ┌────────────┴────────────┐
                    ▼                         ▼
            DummyJSON API            FakeStore API
         (Amazon channel)          (Noon channel)
```

## Backend Clean Architecture Layers

### Domain Layer (`SmartRecon.Domain`)
- Pure C# — zero dependencies
- Entities: `Order`, `ReconciliationIssue`, `SyncLog`, `IntegrationHealth`
- String-constant enums: `ChannelType`, `OrderStatus`, `IssueType`, `IssueStatus`, etc.
- **Rule**: No framework references, no NuGet packages

### Application Layer (`SmartRecon.Application`)
- Business logic, not data access
- DTOs, service interfaces, AutoMapper profile
- **Services**: `ReconciliationService` (core engine), `SyncService`, `OrderService`, `DashboardService`, `AnalyticsService`, `IntegrationHealthService`
- **Rule**: No EF Core, no HTTP clients — depends on interfaces only

### Infrastructure Layer (`SmartRecon.Infrastructure`)
- EF Core DbContext + migrations
- Repository implementations (generic `BaseRepository<T>` + 4 specific repos)
- External API clients (`DummyJsonApiClient`, `FakeStoreApiClient`)
- **Rule**: Never referenced directly by API layer — only through DI interfaces

### API Layer (`SmartRecon.API`)
- ASP.NET Core controllers — thin wrappers, no business logic
- `GlobalExceptionMiddleware` — maps exceptions to HTTP status codes
- `Program.cs` — DI composition root + Polly pipeline registration

## Reconciliation Engine Design

The engine (`ReconciliationService.RunReconciliationAsync`) operates in two passes:

**Pass 1 — Same-ID conflict detection**
```
For each group of orders sharing ExternalOrderId:
  if channels.Count > 1:
    → Duplicate
    if amounts differ across channels:
      → AmountMismatch
    if statuses differ across channels:
      → StatusMismatch
```

**Pass 2 — Missing order detection**
```
For each pair of active channels (A, B):
  for id in A - B:  → Missing (exists in A, not in B)
  for id in B - A:  → Missing (exists in B, not in A)
```

This is O(n) in orders and O(c²·n) in missing detection (c = channel count), which is acceptable at operational scale (<1M orders). For larger datasets, a database-side approach with window functions would be preferred.

## External API Data Normalization

| Source | Maps to | ExternalOrderId | Amount | Status |
|--------|---------|----------------|--------|--------|
| DummyJSON `/carts` | Amazon | cart.id | cart.total | Cycled via `StatusCycle[]` |
| FakeStore `/products` | Noon | product.id | price × 3.67 (AED) | Cycled via `NoonStatusCycle[]` |
| PostgreSQL (seeded) | MerchantWebsite | 1–15 (overlapping) | Formula | Cycled |

The intentional overlap of IDs 1–15 across all three channels generates rich reconciliation data for demonstration.

## Frontend Architecture

- **React Query** manages all server state with 30s stale time and automatic background refetching
- **Axios interceptor** normalises error responses to JavaScript `Error` objects
- **React Hot Toast** for non-blocking operation feedback
- All pages implement three states: Loading, Empty, Error
- **nginx** proxies `/api/*` to backend, eliminating CORS in production

## Data Flow: Full Sync + Reconcile

```
1. POST /api/sync
   ├── SyncService.SyncAllChannelsAsync()
   │   ├── DummyJsonApiClient.GetCartsAsync() [Polly retry/circuit breaker]
   │   ├── Normalize → Order entities → INSERT (skip existing)
   │   ├── FakeStoreApiClient.GetProductsAsync() [Polly retry/circuit breaker]
   │   ├── Normalize → Order entities → INSERT
   │   ├── Seed MerchantWebsite orders (if empty)
   │   └── UPDATE IntegrationHealth per channel
   └── Return SyncResult with per-channel SyncLog

2. POST /api/reconciliation/run
   ├── ReconciliationService.RunReconciliationAsync()
   │   ├── DELETE existing issues (idempotent runs)
   │   ├── Pass 1: Cross-channel conflict detection
   │   ├── Pass 2: Missing order detection
   │   └── INSERT new ReconciliationIssue records
   └── Return ReconciliationResult with counts and duration

3. GET /api/dashboard → Aggregated KPIs from Orders + Issues tables
```
