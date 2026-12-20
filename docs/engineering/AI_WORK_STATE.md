# AI Work State — Friend Peanut (Emad backend)

Living handoff/state record. Update after each verified step. Labels follow
`06_PLANNING/ACCEPTANCE_AND_DELIVERY.md` §1 evidence states.

## Current HEAD

- `2594bdb` — "S0: backend skeleton, architecture tests, and design documents (PLT-01)" (committed)
- AUTH-01 changes below are **uncommitted** working-tree changes on `master`.

## AUTH-01 — Login and Lockout (implemented this step, not committed)

| Part | Status | Evidence |
|---|---|---|
| Credential verification (PasswordHasher), account-active check, lockout counters/trigger/expiry, generic failure outcome, security audit | **VERIFIED** (handler level) | Handler tests in `FriendPeanut.Application.Tests` pass |
| `POST /api/v1/auth/login` endpoint + RFC 9457 Problem Details + rate limiting wiring | **IMPLEMENTED_NOT_VERIFIED** | Endpoint/limiter/exception behavior covered by TestServer tests (D3/D5 below); no live run against a real database yet |
| Audit-fix pass D1–D5 (read-only audit findings) | **FIXED** (see below) | D1 length bound + audit truncation; D2 bounded concurrency retry (3 attempts, tracker reset, generic failure on exhaustion, exactly-one audit per attempt); D3 IP-partitioned limiter; D4 dummy verification (unknown/disabled/locked — timing mitigation only, not identical timing); D5 global safe Problem Details + malformed-hash-as-failure. Tests: 24/24 in Application.Tests |
| EF persistence (`users`, `audit_events`) + migration `20261216085831_InitialIdentity` | **VERIFIED** (2026-12-16) | Local PostgreSQL 18.7 (localhost-only): database `friendpeanut_dev` owned by `friendpeanut_migrator`; migration applied as migrator via `dotnet ef database update --connection`; history row present; tables/indexes verified; runtime role `friendpeanut_app` cannot UPDATE/DELETE `audit_events` or CREATE tables (permission-denied proofs), can INSERT audit + SELECT users. Credentials exist only in the owner's password manager / local secret store — never in repo files |
| Device-proof gate | **BLOCKED** (sub-part) | Port `IDeviceProofValidator`; production adapter fails closed. Mechanism = AUTH-06 / OPEN I-4 (Emad + Yousef). All logins fail closed until AUTH-06 lands |
| MFA branch | **BLOCKED** (sub-part) | MFA-enabled accounts stop at `MfaChallengeRequired` outcome; no challenge created. = AUTH-02 / OPEN I-3 |
| Session/token issuance | **BLOCKED** (sub-part) | Deliberately absent: AUTH-03 / OPEN O-2 (lifetimes + token format undecided). No token is ever issued by AUTH-01 code |
| Lockout/rate-limit numeric values | **DECISION_PENDING** | Typed `AuthLoginOptions` (`Authentication:Login`), startup-validated, no defaults. Values = OPEN I-1 (Emad config, Yousef review) |

### Acceptance criteria implemented (AT-AUTH-01)

Source: `01_SHARED/SCOPE_AND_OWNERSHIP.md` AUTH-01; `API_AND_EVENT_CONTRACTS.md` §3; `BACKEND/SPECIFICATION.md` §5; `DATA_MODEL_AND_INTEGRITY.md` §3.
Criteria: *"Bad/disabled accounts and expired challenges never acquire a session"* — AUTH-01 makes the credential/lockout half of this true: unknown, disabled, locked-out, bad-device-proof, and MFA-pending attempts all return the generic failure outcome and issue no session/token (session issuance itself is AUTH-03). Server-owned login, rate limits, lockout, generic recovery-style responses: implemented as above.

### Exact verification (this step)

- `dotnet build src/backend/FriendPeanut.sln` → **Build succeeded, 0 warnings, 0 errors**
- `dotnet test src/backend/FriendPeanut.sln` → **Architecture.Tests 7/7 passed; Application.Tests 24/24 passed (31/31 total)** (post D1–D5 fixes; earlier AUTH-01 run was 20/20)
- `dotnet ef migrations add InitialIdentity` → generated `Persistence/Migrations/20261216085831_InitialIdentity` (+Designer + snapshot); creates `users`, `audit_events`, unique index `ux_users_normalized_login`. Migration **not applied** (no PostgreSQL available — NOT_RUN, not passed).
- **PostgreSQL integration verification (2026-12-16, real DB `friendpeanut_dev`):** `FriendPeanut.PostgreSql.IntegrationTests` **14/14 passed**; full solution **45/45** (7 architecture + 24 application + 14 integration). Credentials supplied via `FP_PG_MIGRATOR_CONNECTION` / `FP_PG_APP_CONNECTION` environment variables in the runner's process only. Covered: persistence + normalized-login uniqueness (23505), lockout persistence, exactly-one-audit per attempt (success/failure), 10-way parallel failures → exact threshold lockout with no lost increments/duplicated audits/no escaped exceptions, runtime-role denials (audit UPDATE/DELETE + CREATE TABLE → SQLSTATE 42501), HTTP 400/401-generic/204/429/generic-500 against the real endpoint+DB. **Lessons found only by real PostgreSQL:** (1) a plain `bigint` concurrency token must be manually incremented by the aggregate — `ValueGeneratedOnAddOrUpdate` omits it from INSERT (23502); schema unchanged, snapshot aligned (`has-pending-model-changes` clean). (2) Bounded retry needs jittered backoff and a bound comfortably above simultaneous attempts on one account (raised 3 → 12 attempts); exhaustion still fails generically.

### Packages added (Infrastructure only, .NET 10 lines)

EF Core 11.x targets .NET 11 only, so the .NET 10-compatible lines are pinned:
`Microsoft.EntityFrameworkCore 10.0.15`, `Microsoft.EntityFrameworkCore.Design 10.0.15`,
`Microsoft.Extensions.Identity.Core 10.0.16`, `Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`.
Architecture tests now enforce this exact per-project allowlist.

### Deployment-supplied configuration required (no defaults in repo)

- `ConnectionStrings:PostgreSQL` — required; missing value fails startup.
- `Authentication:Login:{MaxFailedAccessAttempts, LockoutDuration, RateLimitPermitLimit, RateLimitWindow}` — all required positive; missing/invalid fails startup (OPEN I-1 values).

## Stage AUTH-03..08 (2026-12-16, uncommitted on top of AUTH-01 work)

| Requirement | Status | Evidence |
|---|---|---|
| AUTH-03 rotating sessions / refresh families / logout / bootstrap | **VERIFIED** (real PG + HTTP) | Login issues opaque hashed tokens; rotation once-only; reuse revokes family (new access token dies); logout/logout-all revoke; security-version mismatch invalidates access; `/me/bootstrap` loads effective scopes server-side. Lifetimes remain deployment config (O-2) |
| AUTH-04 three profiles | **VERIFIED** (data level) | `AccessProfile` on users + seeded roles; TechnicalSupport carries only operational permissions — finance.post denied by evaluator (unit) and no implicit business rights in bootstrap |
| AUTH-05 actions/resource scopes | **VERIFIED** (evaluator + HTTP) | `ResourceAuthorizationService`: unrestricted or exact scoped grant required; tampered resource id denied; empty scope grants nothing |
| AUTH-06 device enrollment lifecycle | **PARTIALLY VERIFIED** | Request→approve→revoke over HTTP+PG (self-approve 403, double-approve 409, revoke cascades certs+sessions). **Proof mechanism BLOCKED (I-4)** — production validator still fail-closed; sessions carry no DeviceId yet |
| AUTH-07 remote eligibility (data/policy) | **PARTIALLY VERIFIED** | `RemoteEligible` flag (default false) + `RemoteEligibilityPolicy` (flag AND approved device) unit-tested; VPN/proxy transport evidence remains Yousef-owned — not implemented |
| AUTH-08 user/grant administration | **VERIFIED** (service+HTTP) | Admin creates users (duplicate ≥409), grants scopes reflected in bootstrap, non-admin 403, deactivation revokes sessions, last-BusinessAdmin self-deactivation 409 `LAST_OWNER_PROTECTED` |
| AUTH-02 MFA/TOTP + recovery | **BLOCKED** | I-3 undecided (TOTP parameters, secret-protection mechanism, recovery channel). Existing boundary intact: MFA-enabled accounts stop at `MfaChallengeRequired`, issue no session |

Migration `20261216144540_IdentityPlatform` applied as `friendpeanut_migrator`; runtime grants extended for the new tables (default privileges already in place). **Lesson:** JSON property-name drift (`Profile` vs `accessProfile`) silently defaulted a created user to BusinessAdmin — caught by the non-admin 403 integration test; property renamed to `AccessProfile` and bootstrap profile asserted in tests.

Exact results (2026-12-16): build **0 warnings/0 errors**; `dotnet test src/backend/FriendPeanut.sln` (env supplied in runner process) → **Architecture 7/7, Application 35/35, PostgreSQL Integration 19/19 — 61/61 total**.

## Stage SUP-01..12 Support (2026-12-16, uncommitted on top of AUTH work)

Traceability matrix: `docs/engineering/SUP_TRACEABILITY.md` (one row per SUP ID).
Migration `20261216154627_SupportPlatform` (15 tables) applied as `friendpeanut_migrator`; runtime grants least-privilege (defaults + explicit S/I/U; no DELETE grants).

| ID | Status | Note |
|---|---|---|
| SUP-01 fleet/overview/heartbeats | VERIFIED | PG HTTP test |
| SUP-02 central log query (cursor, filters) | VERIFIED | PG HTTP tests |
| SUP-03 telemetry ingest/dedup/ACK/gaps + diagnostic bundles | VERIFIED | Unit + PG; secret properties dropped at ingestion |
| SUP-04 network targets/capabilities/preview | IMPLEMENTED | Apply execution blocked (Yousef adapters) |
| SUP-05 broker | BLOCKED | API-side jobs/gateway port done; broker host O-P2 (Yousef) |
| SUP-06 rollback flow | BLOCKED | State machine + cancel done; broker execution blocked |
| SUP-07 VPN management | BLOCKED | Explicit-unsupported reads; provider O-P7 (Yousef) |
| SUP-08 service restart | BLOCKED | Permission mapping done; adapter + step-up blocked |
| SUP-09 backup/restore records+reads | IMPLEMENTED | Execution blocked (tooling/D-07 undecided) |
| SUP-10 release plans | BLOCKED | Step-up-gated; signing/apply blocked |
| SUP-11 audit + step-up | IMPLEMENTED | Audit everywhere verified; step-up fail-closed (AUTH-02) |
| SUP-12 capability boundaries | IMPLEMENTED | Matrix reads explicit; adapters blocked (O-P5/O-P6) |

Exact results: build **0 warnings/0 errors**; `dotnet test src/backend/FriendPeanut.sln` → **Architecture 7/7, Application 41/41, PostgreSQL Integration 29/29 — 77/77 total**. (Capacity snapshot initially 500'd: it counted `audit_events`, which the runtime role deliberately cannot SELECT — removed from the snapshot instead of widening grants.)

## Final assignment reconciliation + Platform stage (2026-12-16, uncommitted)

Consolidated 36-row reconciliation: `docs/engineering/ASSIGNMENT_RECONCILIATION.md`
(**7 VERIFIED · 18 IMPLEMENTED · 11 BLOCKED**). Notable correction recorded there:
AUTH-03 downgraded VERIFIED → IMPLEMENTED (live SignalR disconnect on revoke not
mechanized; connect/negotiate-time validation shipped instead).

PLT-02..08 implemented this stage (backend halves):
- **PLT-02** IMPLEMENTED — RFC 9457 surface everywhere, string-decimal conventions, OpenAPI snapshot at `docs/contracts/openapi/openapi.json` (built-in `Microsoft.AspNetCore.OpenApi`, Development-only mapping); typed Flutter client remains Ayman's.
- **PLT-03** IMPLEMENTED — bootstrap verified (AUTH-03); secure storage is client-side (Ayman).
- **PLT-04** IMPLEMENTED — `ChangesHub` `/hubs/v1/changes` (server-owned groups from grants), durable `outbox_messages` + leased `OutboxPublisherService` (SKIP LOCKED claim, bounded exponential backoff, dead-letter), envelope per CONVENTIONS §9; migration `20261216174327_PlatformRealtime` applied as migrator, app granted S/I/U/**D** on outbox (publisher deletes delivered rows — operational table, not audit). Verified: PG dispatch publish/delete/backoff/dead-letter tests + hub negotiate 401/200 over HTTP. Live Flutter websocket E2E remains Ayman's.
- **PLT-05** BLOCKED (client), **PLT-06** IMPLEMENTED (server verified under SUP-03), **PLT-07** BLOCKED (signed enforcement), **PLT-08** BLOCKED (Flutter).

Exact results: build **0 warnings/0 errors**; `dotnet test src/backend/FriendPeanut.sln` → **Architecture 7/7, Application 41/41, PostgreSQL Integration 32/32 — 80/80 total** (integration runs serialized via assembly attribute: shared-env factories are process-global).

## Next safe task

Resolve the remaining blocking identity decisions with their owners, in order:
1. **I-1/O-2** numeric lockout/rate/session values — Emad proposes, Yousef reviews (config keys already bound and startup-validated).
2. **I-4** device-proof mechanism (completes AUTH-06; unblocks login/refresh device gate and session DeviceId binding) — Emad + Yousef.
3. **I-3** TOTP parameters + secret protection + recovery channel (unblocks AUTH-02) — Emad, Yousef review.
Then implement AUTH-02 (MFA) on the existing `MfaChallengeRequired` boundary, and AUTH-06 proof validation on the existing `IDeviceProofValidator` port.
Mayar's S0 review (Decision 0001 + design docs) also remains outstanding from the S0 gate, as does review of this stage's permission matrix (BusinessAdmin seeded with admin.* only) and interim login/refresh response shapes pending the O-5 OpenAPI freeze.
