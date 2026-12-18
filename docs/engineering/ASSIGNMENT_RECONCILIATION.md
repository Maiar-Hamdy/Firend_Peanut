# Emad Assignment Reconciliation — all 36 requirements

Consolidated reconciliation of Emad's assigned scope (`08_REGISTERS/requirements.json`,
backend = Emad: PLT-01..08, AUTH-01..08, SUP-01..12, OPS-01..08). Detailed per-stage
evidence lives in `SUP_TRACEABILITY.md`, `OPS_TRACEABILITY.md`, and `AI_WORK_STATE.md`;
this document preserves one row per original ID and the reconciled status. Statuses:
`NOT STARTED / IN PROGRESS / BLOCKED / IMPLEMENTED / VERIFIED`. A requirement is
**VERIFIED** only when its full acceptance criteria (including client/operational
halves where the criterion names them) are evidenced; otherwise the external blocker
is named instead of promoting the row.

**Totals: 7 VERIFIED · 18 IMPLEMENTED · 11 BLOCKED · 0 NOT STARTED.**

| ID | Acceptance (short) | Implementation evidence | Test evidence | Status | Blockers / owners |
|---|---|---|---|---|---|
| PLT-01 | 4 backend layers + Flutter boundaries, pinned toolchain; arch checks + clean builds | `src/backend` 4 projects, `global.json` SDK 10.0.400, T-01 arch tests | Build 0/0; arch tests 7/7 | **IMPLEMENTED** | Flutter boundaries half = Ayman (teammate, not in this repo) |
| PLT-02 | Typed API client/errors: HTTPS, string-decimal DTOs, Problem Details, correlation | Server: RFC 9457 everywhere, string-decimal/UUID conventions, `traceId`, OpenAPI snapshot `docs/contracts/openapi/openapi.json` (generated from running Api, Development env) | HTTP tests assert Problem Details shapes/codes; snapshot generated (200, 36.9 KB) | **IMPLEMENTED** | Typed Flutter client = Ayman; correlation header name still OPEN O-1 (Emad+Ayman) |
| PLT-03 | Bootstrap loads effective scopes; rotating credentials in platform secure storage | `GET /me/bootstrap` (effective permissions/scopes/session/device/compatibility) | PG HTTP bootstrap tests (AUTH-03 suite) | **IMPLEMENTED** | Secure storage = Ayman (client) |
| PLT-04 | SignalR refresh hints, dedup, authoritative resync; two devices converge | `ChangesHub` (/hubs/v1/changes, server-owned groups), durable outbox + leased publisher (`OutboxDispatchService`, SKIP LOCKED claim) | PG dispatch tests (publish/delete, backoff, dead-letter); negotiate 401/200 HTTP test | **IMPLEMENTED** | Live websocket client E2E + client dedup/resync UX = Ayman; transport delivery verified at publisher seam, not by a real Flutter client |
| PLT-05 | Connectivity state separated; disconnected clients show last sync, cannot post | Backend: `/health/live|ready` (DB-checked) | PG HTTP health test | **BLOCKED** | Client connectivity UX = Ayman |
| PLT-06 | Structured redacted telemetry, stream sequencing, bounded spool; upload-once, no secrets | Server ingestion/dedup/ACK/redaction (SUP-03) | Unit + PG tests (dup post = duplicates:1, secret dropped) | **IMPLEMENTED** | Client spool = Ayman (PLT-06 client half) |
| PLT-07 | Signed-release compatibility before updates/unsupported writes | Bootstrap compatibility block; release manifest/job records (SUP-10) | Bootstrap asserted in PG tests | **BLOCKED** | Signed enforcement = signing decision + Ayman/Yousef; step-up = AUTH-02 |
| PLT-08 | Bundled fonts/assets, RTL, offline LAN start, Arabic rendering | Backend passes Arabic text through (display names, audit targets) as UTF-8 | Not applicable server-side | **BLOCKED** | Entirely Flutter-owned (Ayman) |
| AUTH-01 | Bad/disabled/expired never acquire a session; lockout+rate limit | `LoginHandler`, PasswordHasher, lockout aggregate, generic 401, audit, limiter | 24 unit + 14 PG integration incl. D1–D5 fixes and 10-way concurrency | **VERIFIED** | — (values remain OPEN I-1 config) |
| AUTH-02 | TOTP enrollment, replay protection, attributable recovery | Boundary only: MFA-enabled login stops at `MfaChallengeRequired`, issues nothing | Handler test asserts no session on MFA path | **BLOCKED** | I-3: TOTP params, secret protection, recovery channel — Emad design, Yousef review |
| AUTH-03 | Hashed rotating refresh, family reuse revokes incl. live connections | Session families, hashed opaque tokens, rotation, reuse→family revoke, logout/all, bootstrap | Unit rotation/reuse tests + PG HTTP (login→refresh→reuse→401, logout, deactivation invalidation) | **IMPLEMENTED** | **Downgraded from earlier VERIFIED claim:** transport-level disconnect of already-connected SignalR clients on revoke is not mechanized (validate-at-connect + negotiate gate only). Lifetimes OPEN O-2 (config-bound) |
| AUTH-04 | BusinessAdmin / scoped BusinessUser / TechnicalSupport; support ≠ finance power | `AccessProfile` + seeded roles; TS seeded operational set only | Unit evaluator tests + PG bootstrap assertions | **VERIFIED** | BusinessAdmin full matrix undecided (seeded admin.* only) — does not affect AT-AUTH-04 |
| AUTH-05 | Per-action + per-resource authorization; empty = none; URL tamper denied | `ResourceAuthorizationService` over roles/grants; all endpoints enforce | Unit tamper tests + PG 401/403 HTTP tests | **VERIFIED** | — |
| AUTH-06 | Sessions bound to approved-device proof | Enrollment lifecycle (request→approve→revoke, certs, session cascade) | PG HTTP lifecycle tests | **IMPLEMENTED** | Proof mechanism BLOCKED (I-4, Emad+Yousef); production validator fail-closed (`Session.DeviceId` stays null) |
| AUTH-07 | Remote only for 3 designated people on approved devices | `RemoteEligible` flag + `RemoteEligibilityPolicy` (flag ∧ approved device) | Unit policy matrix (4 cases) | **IMPLEMENTED** | Transport/VPN evidence BLOCKED (Yousef, O-P7) |
| AUTH-08 | User/grant admin, audit, last-owner safeguard | `AdminUserService` + endpoints, security-version bumps, session revocation on deactivate | Unit last-owner tests + PG admin HTTP flow (create/grant/409/403) | **VERIFIED** | — |
| SUP-01 | Fleet dashboard: health, devices, last seen, versions; offline = last observed | Overview/devices endpoints + heartbeats | PG `Fleet_overview_and_heartbeat_flow` | **VERIFIED** | — |
| SUP-02 | Central log search/correlation without secrets | `GET /support/logs` keyset cursor + filters | PG log pagination test | **VERIFIED** | — |
| SUP-03 | Bounded telemetry batches, dedup/quota/gaps, diagnostic bundles | Ingestion service + bundles (see SUP_TRACEABILITY) | 5 unit + PG tests | **VERIFIED** | — |
| SUP-04 | Network config from app with capability discovery | Targets/capabilities reads + previews (plan hash, version conflict) | PG preview 409/200 tests | **IMPLEMENTED** | Apply execution BLOCKED (Yousef adapters/inventory) |
| SUP-05 | Privileged broker (signature/nonce/expiry/allowlist) | API-side jobs/nonce store/gateway port, fail-truthful | Step-up gate test; gateway unavailable path | **BLOCKED** | Broker host/IPC (Yousef, O-P2) |
| SUP-06 | Safe apply + autonomous rollback | Persisted state machine, pre-apply cancel | Cancel 404/state tests | **BLOCKED** | Broker rollback execution (Yousef) |
| SUP-07 | VPN/device/policy management | `GET /support/vpn/devices|policy` explicit-unsupported | PG asserts `supported:false` | **BLOCKED** | Provider (Yousef, O-P7) |
| SUP-08 | Service health/controlled restart | Operation mapping + step-up gate | Shared step-up test | **BLOCKED** | OS adapter (Yousef) + AUTH-02 |
| SUP-09 | Backup/restore workspace; restore drill proves recovery | `backup_runs`/`restore_drills` records + reads + recording endpoints | PG record/read tests | **IMPLEMENTED** | Execution tooling/RPO BLOCKED (D-07/O-P8, owner decision) |
| SUP-10 | Signed release planning/apply | Manifest/job records; plan creation behind step-up | Step-up 403 evidence | **BLOCKED** | Signing/apply (Yousef/Ayman + AUTH-02) |
| SUP-11 | Audit + step-up for privileged actions | Audit on every support mutation; `IMfaStepUpValidator` fail-closed | PG step-up 403 test; audit assertions suite-wide | **IMPLEMENTED** | Completion BLOCKED on AUTH-02 (I-3) |
| SUP-12 | Recovery/capability boundaries, no false promises | Capability matrix reads with explicit unsupported reasons | PG capabilities/vpn assertions | **IMPLEMENTED** | Adapters BLOCKED (O-P5/O-P6) |
| OPS-01 | Signed Windows installer, offline prerequisites | Readiness: health probes, bootstrap compatibility, fail-fast config | PG health HTTP test | **BLOCKED** | Installer/signing (Ayman+Yousef) |
| OPS-02 | Mobile packaging + secure profiles | Server enrollment/eligibility exists | Enrollment HTTP tests | **BLOCKED** | Packaging (Ayman); MFA (AUTH-02) |
| OPS-03 | Server deployment: identities, TLS, DB, broker, auto-start | Health/readiness, localhost-only PG verified, no auto-migration at startup | PG health test; restart proven in setup | **IMPLEMENTED** | Site deployment execution BLOCKED (Yousef inventory) |
| OPS-04 | Private remote-access verification | Eligibility policy; loopback-only PostgreSQL (no LAN listener, connection refused) | Listener + policy evidence from setup stage | **IMPLEMENTED** | Real VPN verification BLOCKED (Yousef) |
| OPS-05 | Legacy extraction/staging; duplicates must not duplicate | Import batches/staging dedup by source key, row hashes, extractor port fail-closed | Unit flow + PG import HTTP flow; extract asserts 503 | **IMPLEMENTED** | `.mdb` extraction execution BLOCKED (Access provider/authoritative copies) |
| OPS-06 | Reconciliation + cutover gates | Dry-run reports, discrepancy gating, accept→cutover-ready states | Unit + PG flow (mismatch 409 → clean accept) | **IMPLEMENTED** | Domain posting BLOCKED (Yara/Mayar openings) |
| OPS-07 | Measured recovery/capacity drills | Live capacity snapshot; measured drill records (duration/RPO fields) | PG capacity + record tests | **IMPLEMENTED** | Timed restore execution BLOCKED (D-07) |
| OPS-08 | Training/handover evidence bundle | This document + SUP/OPS matrices + AI_WORK_STATE + learning guide | Stage evidence recorded at each gate | **IMPLEMENTED** | Training delivery/installers BLOCKED (owner/Ayman/Yousef) |

## Gaps discovered during reconciliation (now explicit)

1. **AUTH-03 downgraded VERIFIED → IMPLEMENTED**: live SignalR connection teardown on revoke is not mechanized (mitigations shipped: connect-time + negotiate-time validation). Owner: Emad design + Yousef review.
2. **PLT-04 live-transport evidence is seam-level** (publisher capture + negotiate auth), not a real Flutter websocket client — by ownership, not omission.
3. **OpenAPI snapshot** is generated from a running Development host with dummy local config (DB unreachable warnings expected); CI regeneration is not yet wired.
4. No requirement was found with zero tests; every IMPLEMENTED row has at least handler/unit or HTTP+PG evidence. BLOCKED rows have boundary tests asserting the fail-closed/unsupported behavior where a boundary exists.
