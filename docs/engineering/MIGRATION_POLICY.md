# Friend Peanut — Migration Coordination Policy (S0-5)

**Status:** Policy record only; no migration, script, or database is created by this document.
**Sources:** `01_SHARED/DATA_MODEL_AND_INTEGRITY.md` §8 ("DATA §8") and §§3–7 ownership rows, `01_SHARED/ENGINEERING_CHARTER.md` §§4,7,8 ("CHARTER"), Emad `WORK_PACKAGE.md` §§1–3,7 — all under `PERSON_EMAD/`. Release/backup evidence rules cross-reference `docs/architecture/OPERATIONS_PROTOCOL.md` §8 (O-P8/D-07).

## 1. Ownership of mappings and migrations

- **Each domain owner authors and tests their own mappings.** Schema is owned by EF Fluent API configurations and reviewed migrations — no `EnsureCreated`, no startup DDL, no accidental production sample seeds. (CHARTER §4, §7)
- Ownership by area (DATA §§3–7): **Emad** — identity/platform tables (`users`, `resource_grants`, `devices`, `sessions`, `refresh_tokens`, `mfa_challenges`, `idempotency_requests`, `outbox_messages`, `audit_events`) and support/telemetry/operations tables; **Yara** — catalog, stock, manufacturing, agriculture tables; **Mayar** — finance, trade, report/AI persistence tables.
- Planned path: `src/backend/FriendPeanut.Infrastructure/Persistence/Migrations/` is **coordinated** by Emad; domain mappings remain authored by Yara/Mayar. (WORK_PACKAGE §2)

## 2. Emad's coordination responsibilities

- **One migration sequence**, coordinated by Emad, who reviews shared document keys and enum/version changes. (DATA §8 step 2; CHARTER §7)
- Coordination ≠ authorship: *"Coordinate migrations and contracts without taking ownership away from domain authors"* (WORK_PACKAGE §1). Emad does not silently edit another owner's mappings; incompatibilities are recorded in the decision register. (CHARTER §7)
- Emad coordinates backup/update/import orchestration and the reviewed release/migration compatibility evidence bundle (WORK_PACKAGE §3.6, S10 row).

## 3. Shared schema and ordering rules

- **Serialize migrations touching shared tables.** (CHARTER §7)
- Shared/co-owned tables that trigger serialization include: `documents` (Yara, shared with Mayar), `document_reversals` (Yara + Mayar), `trade_stock_links` (Mayar + Yara), `contractor_finance_links`/`trip_finance_links` (Yara + Mayar), `notifications` (Emad + domain facts). (DATA §§4–6)
- Append-only history (`stock_ledger_entries`, journals, `audit_events`) is protected by constraints/triggers/privileges and correction workflows; referenced master data is deactivated, not deleted; business-history FKs are `ON DELETE RESTRICT`. (CHARTER §4; DATA §1)
- Application roles cannot update/delete audit or ledger rows; separate migration/maintenance identities own DDL and narrowly authorized retention. (DATA §3)

## 4. Fresh-database and upgrade verification

For every migration change, the domain owner + Emad test (DATA §8 step 3; ACCEPTANCE T-02):
- **Fresh database** builds all FKs/checks/indexes.
- **Upgrade from the previous supported release** applies cleanly.
- Posted-data immutability holds and app-role privilege limits are enforced.

## 5. PostgreSQL integration-test expectations

- Use **real PostgreSQL** integration tests for locks and transactions; EF InMemory is not a substitute for transaction evidence. (CHARTER §8)
- Test runners: platform-supported PostgreSQL test containers **or isolated instances** are suitable; runner availability must be validated rather than assumed on site. (BACKEND §16)
- CI includes migration validation appropriate to the change. (CHARTER §8)

## 6. Backup, inspection, and release requirements

- **Take tested backups and inspect the SQL before applying to site.** (DATA §8 step 4)
- No unattended production schema migration: implementation produces reviewed artifacts and runbooks; actual deployment follows the release procedure and owner-authorized operational scope. (CHARTER §8)
- Release deliverables include EF migrations/reviewed SQL, data dictionary, and accepted seed catalogs (Emad + Yara + Mayar). (ACCEPTANCE §4)

## 7. Expand/contract and maintenance windows

- Use **expand/contract** for client-compatible changes where practical.
- A single-server upgrade may require a **declared maintenance window**.
- **Do not promise zero downtime** or automatic rollback of arbitrary data transformations. (DATA §8 step 5; NETSEC §10)

## 8. Rollback vs forward-fix

- **Destructive schema rollback is not the default.** Prefer **forward correction**.
- Restoring a prior backup requires reconciliation of any newer writes and an explicit recovery plan. (DATA §8 step 6)

## 9. API startup rule

- **No API-start automatic migration** — no `EnsureCreated`, no startup DDL. Migrations are applied deliberately through the reviewed release procedure, never because the API booted or an agent generated them. (DATA §8 step 4; CHARTER §§4,8; WORK_PACKAGE §7 boundary; NETSEC §10: "EF migrations do not run automatically on API startup")

## 10. OPEN decisions (nothing invented)

| # | Item | Owner | Source |
|---|---|---|---|
| M-1 | Migration tooling recorded at first AUTH-01 mappings (2026-12-16): EF Core migrations generated with `dotnet ef` against a design-time `IDesignTimeDbContextFactory` (no credentials, no startup-project dependency); application to a database remains a deliberate release operation, never API startup. **Pending Mayar review** (this record is not his approval) | Emad (recorded); Mayar review | CHARTER §4; DATA §8 |
| M-2 | "Previous supported release" window — how many releases back upgrade must be tested | Emad + Mayar (Backend Lead) | DATA §8 step 3 (undefined) |
| M-3 | Backup tooling, retention, RPO/RTO targets (D-07) | Business/owner decision; Yousef site evidence | NETSEC §10; `OPERATIONS_PROTOCOL.md` O-P8 |
| M-4 | Who declares a maintenance window / authorizes site application | Release procedure owner (CTO governance) | DATA §8 step 5; CHARTER §8 (procedure referenced, authority unnamed) |

*Traceability check:* §§1–9 restate only DATA §8 steps 1–6, CHARTER §§4/7/8, DATA §§1,3–7 ownership rows, and WORK_PACKAGE §§1–3/7. §10 lists the points those sources leave unspecified; no tooling, script, or database setting is asserted anywhere in this document.
