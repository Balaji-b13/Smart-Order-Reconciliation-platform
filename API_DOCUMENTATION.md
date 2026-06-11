# API Documentation — SmartRecon

Base URL: `http://localhost:5000/api`  
Swagger UI: `http://localhost:5000/swagger`

---

## Orders

### `GET /api/orders`
Returns all orders, optionally filtered by channel.

**Query parameters**
| Param | Type | Description |
|-------|------|-------------|
| `channel` | string? | Filter by `Amazon`, `Noon`, or `MerchantWebsite` |

**Response** `200 OK`
```json
{
  "orders": [
    {
      "id": "3fa85f64-...",
      "externalOrderId": "1",
      "channel": "Amazon",
      "customerName": "Amazon Customer #1",
      "amount": 250.00,
      "status": "Delivered",
      "createdAt": "2024-01-15T00:00:00Z",
      "syncedAt": "2024-06-11T10:00:00Z",
      "issueCount": 3
    }
  ],
  "totalCount": 55,
  "countByChannel": { "Amazon": 20, "Noon": 20, "MerchantWebsite": 15 }
}
```

---

### `GET /api/orders/{id}`
Returns a single order by internal UUID.

**Response** `200 OK` | `404 Not Found`

---

## Sync

### `POST /api/sync`
Triggers sync for all channels or a specific channel.

**Request body** (optional)
```json
{ "channel": "Amazon" }
```
If body is empty or `channel` is null, all channels are synced.

**Response** `200 OK` — Full sync:
```json
{
  "syncLogs": [...],
  "totalOrdersSynced": 45,
  "overallStatus": "Success",
  "totalDurationMs": 1432
}
```
**Response** `200 OK` — Single channel:
```json
{
  "id": "...",
  "channel": "Amazon",
  "status": "Success",
  "message": "Successfully synced 20 orders from Amazon",
  "ordersSynced": 20,
  "durationMs": 523,
  "createdAt": "2024-06-11T10:00:00Z"
}
```

---

### `GET /api/sync/logs`
Returns recent sync history.

**Query parameters**: `count` (int, default 50)

**Response** `200 OK` — Array of `SyncLog`

---

### `POST /api/sync/retry/{id}`
Retries a failed sync by SyncLog UUID. Returns error if log was successful.

**Response** `200 OK` | `404 Not Found` | `409 Conflict`

---

## Reconciliation

### `POST /api/reconciliation/run`
Clears previous issues and runs the full reconciliation engine.

**Response** `200 OK`
```json
{
  "totalIssuesFound": 87,
  "duplicateCount": 15,
  "missingCount": 50,
  "amountMismatchCount": 15,
  "statusMismatchCount": 7,
  "durationMs": 84,
  "runAt": "2024-06-11T10:05:00Z",
  "message": "Reconciliation completed. Found 87 issue(s) across 55 orders."
}
```

---

### `GET /api/reconciliation/issues`
Returns paginated reconciliation issues.

**Query parameters**
| Param | Type | Description |
|-------|------|-------------|
| `page` | int | Page number (default 1) |
| `pageSize` | int | Items per page (default 20) |
| `issueType` | string? | `Duplicate`, `Missing`, `AmountMismatch`, `StatusMismatch` |
| `status` | string? | `Open`, `Investigating`, `Resolved`, `Ignored` |

**Response** `200 OK`
```json
{
  "issues": [...],
  "totalCount": 87,
  "page": 1,
  "pageSize": 20,
  "totalPages": 5
}
```

---

### `GET /api/reconciliation/issues/{id}`
Returns a single issue with linked order data.

**Response** `200 OK` | `404 Not Found`

---

### `PUT /api/reconciliation/issues/{id}/status`
Updates the workflow status of an issue.

**Request body**
```json
{ "status": "Investigating" }
```
Valid values: `Open`, `Investigating`, `Resolved`, `Ignored`

**Response** `200 OK` (updated issue) | `400 Bad Request` (invalid status) | `404 Not Found`

---

## Dashboard

### `GET /api/dashboard`
Returns aggregated KPIs for the main dashboard.

**Response** `200 OK`
```json
{
  "totalOrders": 55,
  "reconciledOrders": 0,
  "duplicateOrders": 15,
  "missingOrders": 50,
  "amountMismatches": 15,
  "statusMismatches": 7,
  "openIssues": 87,
  "resolvedIssues": 0,
  "reconciliationSuccessRate": 0.0,
  "ordersByChannel": { "Amazon": 20, "Noon": 20, "MerchantWebsite": 15 },
  "recentIssues": [...],
  "lastUpdated": "2024-06-11T10:05:01Z"
}
```

---

## Analytics

### `GET /api/analytics/issues`
Returns issue analytics broken down by type, status, channel, and daily trend.

### `GET /api/analytics/channels`
Returns per-channel order counts, issue counts, health scores, and summaries.

---

## Integrations

### `GET /api/integrations/health`
Returns connection health for all three channels.

**Response** `200 OK` — Array of:
```json
{
  "id": "...",
  "channel": "Amazon",
  "status": "Healthy",
  "responseTime": 312,
  "failureCount": 0,
  "lastChecked": "2024-06-11T10:00:00Z",
  "lastSyncStatus": "Success",
  "lastSyncAt": "2024-06-11T10:00:00Z"
}
```

### `POST /api/integrations/health/refresh`
Ensures default health records exist for all channels.

---

## Error Response Format

All errors return a consistent JSON envelope:

```json
{
  "status": 404,
  "error": "Issue abc123... not found",
  "timestamp": "2024-06-11T10:00:00Z"
}
```

| HTTP Status | Trigger |
|-------------|---------|
| 400 | Invalid input / argument error |
| 404 | Resource not found |
| 409 | Conflict (e.g., retrying a successful sync) |
| 502 | External API HTTP error |
| 504 | External API timeout |
| 500 | Unexpected server error |

---

## Health Check

### `GET /health`
Liveness probe for Docker health checks.

**Response** `200 OK`
```json
{ "status": "healthy", "timestamp": "2024-06-11T10:00:00Z" }
```
