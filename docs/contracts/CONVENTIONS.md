# Friend Peanut — API/Event Contract Conventions (S0-2)

**Status:** Conventions extracted from the specifications only; no endpoint, DTO, or code is created by this document.
**Authority:** `01_SHARED/API_AND_EVENT_CONTRACTS.md` (contract coordinator: Emad), `01_SHARED/ARCHITECTURE_AND_DATA_STRUCTURES.md`, `01_SHARED/DATA_MODEL_AND_INTEGRITY.md`, `01_SHARED/ENGINEERING_CHARTER.md`, `02_TEAM_SPECIFICATIONS/BACKEND/SPECIFICATION.md` (all under `PERSON_EMAD/`). Paths below cite those files by section/line of edition 2.0.

## 1. Versioning and routes

| Convention | Value | Source |
|---|---|---|
| REST base (internal HTTPS) | `/api/v1` | API §1 |
| SignalR hub (authenticated) | `/hubs/v1/changes` | API §1 |
| No client access to PostgreSQL | all clients use the API | API §1; CHARTER §4 |

## 2. JSON, identifiers, time

| Convention | Rule | Source |
|---|---|---|
| Naming | JSON **camelCase** | API §1 |
| Identifiers | UUIDs serialized as strings (DB PKs are UUID) | API §1; DATA §1 |
| Instants | UTC ISO-8601 with `Z`; server supplies time, client timestamps are diagnostic only | API §1 |
| Business dates | `YYYY-MM-DD`, plus explicit accounting period/season where relevant | API §1 |
| DB time types | `timestamptz` for instants, `date` for business dates | DATA §1 |

## 3. Numeric serialization

| Convention | Rule | Source |
|---|---|---|
| Decimals on the wire | Quantities, prices, rates, amounts are JSON **strings** (e.g. `"quantity":"0.750"`); clients never convert authoritative financial strings through `double` | API §1 |
| Aggregate `version` | PostgreSQL `bigint` concurrency token, incremented every mutation, serialized as a **decimal string**; do not copy SQL Server `rowversion` | API §1; DATA §1 |
| DB precision (reference) | quantity `numeric(18,3)`, unit price `numeric(18,4)`, money `numeric(18,2)`, conversion/FX `numeric(18,6)`; never truncate silently | DATA §1 |

## 4. Success status semantics

| Case | Status | Source |
|---|---|---|
| New resource created | `201` + `Location` | API §1 |
| Synchronous command success | `200` / `204` | API §1 |
| Durable job accepted | `202` with `jobId` + status URL; never `200 success:true` before the job finishes | API §1 |

## 5. Error semantics and Problem Details

Status mapping: missing precondition `428`; stale `If-Match` `412`; insufficient quantity / invalid transition `409`; invalid input `400` with field errors; no session `401`; insufficient permission/scope `403` (or `404` under a consistent non-disclosure policy). (API §1)

Error body is RFC 9457 Problem Details (successor to RFC 7807), extended with `code`, `messageAr`, `traceId`, and `errors`; never expose stack traces, SQL, or secrets. Clients map `code` and field keys, never English text. (API §2; BACKEND §3)

```json
{
  "type": "urn:friend-peanut:problem:insufficient-stock",
  "title": "Insufficient stock",
  "status": 409,
  "detail": "The requested input exceeds available quantity.",
  "instance": "/api/v1/production-orders/77777777-7777-4777-8777-777777777777/complete",
  "code": "INSUFFICIENT_STOCK",
  "messageAr": "الرصيد المتاح لا يكفي للعملية المطلوبة",
  "traceId": "example-trace-id",
  "errors": { "inputs[0].quantity": ["Quantity exceeds availability"] }
}
```

## 6. Correlation

- Every request carries correlation; PLT-02 requires "request correlation" end-to-end. (SCOPE PLT-02; SPRINT S1)
- `traceId` appears in Problem Details (§5), in Operations Broker results (API §7), and in SignalR events (API §8); support logs are searchable by `traceId` (API §6, BACKEND §14).
- **OPEN:** no correlation header name/mechanism is specified. Owner: Emad (contract coordinator, API header) with Ayman (client) — to be fixed before S1 client integration; not invented here.

## 7. Pagination, sorting, filtering

- Default `pageSize` **25**, maximum **100**. (API §1)
- Keyset cursor for ledgers, logs, and audit; stable sort with ID tie-break. (API §1)
- Filter/sort fields use allowlists; exports reuse the same normalized filter and scope evaluation. (API §1)

## 8. Idempotency and optimistic concurrency

- Every business mutation requires an `Idempotency-Key` (opaque, bounded UUID/string) and, for an existing aggregate, a current `If-Match`. (API §1)
- Same actor + operation + key + same payload → prior committed outcome returned. Same key + changed payload → `409 IDEMPOTENCY_CONFLICT`. (API §1)
- Credentials/auth responses are never persisted in a generic idempotency store; telemetry dedupes by stream sequence; read-only AI prompts create no financial idempotency records. (API §1)
- Idempotency records table: unique actor+operation+key, canonical payload hash, outcome, expiry, no secrets (DATA §3, Emad-owned).

## 9. SignalR events

- Envelope: `eventId` (UUID string), `type`, `schemaVersion` (integer, currently `1` in the example), `resourceType`, `resourceId`, `resourceVersion` (string), `occurredAtUtc`, `traceId`, `payload` (minimal refresh hint, e.g. `{"refreshRequired":true}`). (API §8)
- Event types include `DocumentStatusChanged`, `StockBalanceChanged`, `ProductionOrderChanged`, `TradeDocumentChanged`, `FinanceBalanceChanged`, `NotificationCreated`, `PermissionsChanged`, `DeviceHealthChanged`, `OperationsJobChanged`, `ExportJobChanged`, `TelemetryHealthChanged`. (API §8)
- Server-owned group membership from current session/action/resource scope; clients cannot join arbitrary groups; reconnect triggers `/me/bootstrap` + authorized refresh (API §8).

## 10. OPEN items (not specified — decisions required, nothing invented)

| # | Item | Owner (per spec) | Source |
|---|---|---|---|
| O-1 | Correlation header name/mechanism | Emad (contract coordinator) + Ayman (client) | identified in §6 above |
| O-2 | Exact token/session timeouts — "configuration reviewed in S0" | Emad (S0 review); Yousef reviews security changes | API §3 |
| O-3 | D-03 discrepancy policy: whether stock may post before financial discrepancy approval; until resolved, mismatch finalization is blocked, exact matches proceed; unresolved → `POLICY_PENDING` or non-posting review record | Business decision — Yara/Mayar domain owners | API §5 |
| O-4 | Full error-`code` catalog (only `INSUFFICIENT_STOCK`, `IDEMPOTENCY_CONFLICT`, `POLICY_PENDING` named) | Emad coordinator + domain authors (Yara/Mayar) | API §2, §5 |
| O-5 | Per-resource filter/sort allowlists and concrete DTO fields | Domain authors, frozen in OpenAPI per sprint before UI integration | API §4, §9 |

*Contradiction check:* §§1–9 were re-read against API §§1–2/5–9, DATA §1/§3, CHARTER §§3–4, BACKEND §3. No contradictions found between this document and those sections; §10 lists only items the specifications leave open.
