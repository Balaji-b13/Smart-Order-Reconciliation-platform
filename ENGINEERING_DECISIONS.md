# Engineering Decisions Document

## Three Key Tradeoffs

### 1. Idempotent Reconciliation vs. Issue History Preservation

**Decision**: The reconciliation engine deletes all previous issues before each run.

**Tradeoff**:
- **Pro**: Prevents duplicate detection on repeated runs; dashboard counts are always accurate; no need for deduplication logic.
- **Con**: Loses the audit trail of when issues were first detected; operators lose context on issue age.

**Production improvement**: Add a `RunId` (Guid) to each `ReconciliationIssue`. On each run, INSERT new issues with a new `RunId` and mark stale ones as `Superseded`. This preserves history while keeping current counts accurate.

---

### 2. String Constants vs. Enums for Channel/Status Types

**Decision**: Used static string-constant classes (`ChannelType`, `OrderStatus`, etc.) instead of C# `enum` types.

**Tradeoff**:
- **Pro**: EF Core stores human-readable strings in the database (no magic numbers); JSON serialization is clean; new channels can be added without a migration; the frontend TypeScript types match the DB values exactly.
- **Con**: No compile-time exhaustiveness checking; typos in business logic aren't caught at compile time.

**Production improvement**: Use `SmartEnum` (from Ardalis.SmartEnum) to get both string values and exhaustiveness checking.

---

### 3. Pairwise Missing Detection vs. Reference Channel Model

**Decision**: Missing orders are detected pairwise (every channel compared against every other), not against a single "source of truth" channel.

**Tradeoff**:
- **Pro**: No assumption about which channel is authoritative; works even when a channel has zero orders; naturally extensible to new channels.
- **Con**: For 3 channels, O(c² · n) = 3 comparisons, generating potentially many `Missing` issues (an order absent from 2 channels generates 2 separate issues). This can appear noisy.

**Production improvement**: Introduce the concept of a "primary" channel per merchant (configurable), and only check whether orders in secondary channels exist in the primary.

---

## Known Limitations

| Limitation | Impact | Mitigation |
|-----------|--------|------------|
| FakeStore API returns **products**, not orders | Reconciliation between Amazon (carts) and Noon (products) shows real mismatches but the business semantics are simulated | For a real integration, use actual order APIs with authenticated access |
| No authentication/authorization | Any user can trigger sync or modify issue statuses | Add JWT/OAuth2 middleware; role-based access (viewer vs. operator) |
| Reconciliation engine runs in-process synchronously | Large datasets (~100k+ orders) will cause HTTP timeouts | Move to background job (Hangfire, .NET BackgroundService) with SSE/WebSocket progress updates |
| No pagination on Orders page | DOM renders all orders at once | Add server-side pagination to `GET /api/orders` endpoint |
| Missing orders capped at 20 per channel pair | Prevents flooding issues table during first sync | Make configurable; add a "show all" override |

---

## Production Improvements

### Security
- [ ] JWT authentication with role-based access control
- [ ] API rate limiting (ASP.NET Core rate limiting middleware)
- [ ] Secret management via Azure Key Vault / AWS Secrets Manager
- [ ] HTTPS termination at nginx with proper TLS certificates
- [ ] Input validation with FluentValidation on all DTOs

### Performance
- [ ] Redis cache for dashboard aggregations (5-minute TTL)
- [ ] Background job queue (Hangfire) for sync operations
- [ ] Database connection pooling tuning for Npgsql
- [ ] Pagination on all list endpoints
- [ ] Database indexes reviewed with `EXPLAIN ANALYZE`

### Reliability
- [ ] Outbox pattern for sync events (guarantee at-least-once delivery)
- [ ] Idempotency keys on sync endpoints (prevent double-sync)
- [ ] Alerting on reconciliation issues exceeding threshold (PagerDuty/Slack webhook)

---

## Testing Strategy

### Unit Tests (implemented)
- `ReconciliationServiceTests`: 6 tests covering all 4 issue types, edge cases (no orders, invalid status update), and boundary conditions
- `SyncServiceTests`: Guard clause tests for retry logic

### Integration Tests (strategy)
```
Test: Full sync + reconcile produces expected issue counts
  1. Seed known orders (controlled amounts/statuses)
  2. POST /api/sync → verify orders inserted
  3. POST /api/reconciliation/run → assert exact issue counts
  4. GET /api/reconciliation/issues → verify issue details

Tools: xUnit, EF Core InMemory (or Testcontainers/PostgreSQL for real queries)
```

### End-to-End Tests (strategy)
```
Tools: Playwright
Scenarios:
  - User syncs all channels → sees order count update on dashboard
  - User runs reconciliation → issues table populated
  - User updates issue status → status badge changes without page reload
  - User retries a failed sync → new SyncLog appears
```

### Contract Tests
- Snapshot test the DummyJSON and FakeStore response schemas
- Alert if external API changes break normalization

---

## Monitoring Strategy

### Metrics to track
| Metric | Alert threshold |
|--------|----------------|
| Reconciliation success rate | < 80% → PagerDuty P2 |
| Sync failure count per channel | > 3 consecutive → PagerDuty P1 |
| External API response time | > 5s → Slack warning |
| Open issue count (unacknowledged) | > 100 → Daily digest email |
| DB connection pool exhaustion | Any → PagerDuty P1 |

### Tooling
- **Serilog** → structured JSON logs → **Elasticsearch** or **Azure Monitor**
- **Prometheus** metrics endpoint (`/metrics`) via `prometheus-net`
- **Grafana** dashboards for reconciliation rate over time

---

## Caching Strategy

### What to cache
| Data | Cache | TTL | Invalidation |
|------|-------|-----|--------------|
| Dashboard KPIs | Redis | 60s | Invalidate on sync/reconciliation |
| Analytics charts | Redis | 5 min | Invalidate on reconciliation |
| Integration health | Redis | 30s | Invalidate on sync |
| Order list | No cache | — | Frequently updated |
| Individual issue | No cache | — | Status changes often |

### Why Redis (not in-process)
- Dashboard is read from multiple API replicas in production
- In-process `IMemoryCache` would show inconsistent data across replicas
- Redis provides a single source of truth with pub/sub cache invalidation
