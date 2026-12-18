# Friend Peanut — Project Learning Guide

**Audience:** the project owner. This guide explains *what* we build, *why*, *how the architecture works*, and *how we verify it*. It is a learning aid, **not** an engineering specification — the authoritative sources remain the files in `PERSON_EMAD/` (`01_SHARED/`, `02_TEAM_SPECIFICATIONS/`, `03_INDIVIDUALS/`, `06_PLANNING/`, `08_REGISTERS/requirements.json`) and, inside this repo, `docs/contracts/CONVENTIONS.md`, `docs/architecture/`, `docs/engineering/`, and `docs/decisions/`.

> **Living document.** Update the status notes here as each phase is implemented, so this guide always reflects reality rather than intention.

## How to read the status labels

| Label | Meaning |
|---|---|
| ✅ Implemented & verified | Code/documents exist **and** a check was actually run and passed |
| 🔨 Planned | Specified in the plan, not yet built |
| ⛔ Blocked / awaiting decision | Cannot be finalized until a named person decides something (listed) |

Current overall picture: **S0 (Emad scope) artifacts are complete and build/test-verified, pending Mayar's independent review.** Everything from S1 onward is 🔨 planned. Nothing else is claimed as done anywhere in this guide.

---

## 1. The big picture: what Friend Peanut is

Friend Peanut is a central business system for a peanut processing/agriculture company: six warehouses, three factories, farming seasons, purchases/sales, finance and partners, reports, a read-only AI assistant ("Friend AI"), and an in-app TechnicalSupport workspace that can manage supported network/security operations and fleet logs. (Source: `02_TEAM_SPECIFICATIONS/BACKEND/SPECIFICATION.md` §1; `01_SHARED/SCOPE_AND_OWNERSHIP.md`, Product boundary.)

Key facts that shape every technical decision:

- **One server, one database.** An on-premises Windows Server (i7, 32 GB) runs everything; PostgreSQL is the single authoritative database and every client (installed Windows app, approved phones) talks to the API over HTTPS — never directly to the database. (CHARTER §4)
- **Arabic, RTL, offline-capable LAN.** Installed clients must work on the local network without public internet; remote access is a private VPN for three named people only. (SCOPE, Product boundary; NETWORK_SECURITY §2)
- **Money and stock must be exact.** Quantities like `0.750 L` must survive end-to-end (the old prototype rounded them — a defect we must never repeat). (`BACKEND/SPECIFICATION.md` §4)
- **S0–S10 are dependency gates, not calendar sprints.** There are no deadlines; a phase is "done" when its acceptance evidence exists. (`06_PLANNING/SPRINT_PLAN.md` preamble)

### The people (ownership matters — see Glossary: *ownership ring*)

| Person | Role |
|---|---|
| Ayman Mossad | CTO + Flutter Team Lead |
| Mayar | Backend Team Lead; owns finance/trade/reports/AI-API scope; **reviews Emad's work** |
| **Emad** (this repo) | Backend platform, identity/session/device, shared transaction/idempotency/outbox infrastructure, support control plane, migration coordination |
| Yara | Catalog, stock kernel, manufacturing, agriculture |
| Yousef Hesham | Network/Security owner; site inventory, VPN, privileged adapters; reviews identity/operations work |
| Mohamed Nabil | Local AI runtime/model owner |
| Shahanda Ashraf | Flutter UI implementation |

Review ring (nobody approves their own code): Emad reviews Yara → Yara reviews Mayar → Mayar reviews Emad. (CHARTER §7)

---

## 2. The backend architecture in one picture

We use **Clean Architecture** with four projects. Arrows mean "depends on / may reference":

```mermaid
flowchart TD
    Api["FriendPeanut.Api<br/>HTTP endpoints, auth middleware, composition root"]
    Infra["FriendPeanut.Infrastructure<br/>EF Core, Identity, outbox worker, SignalR, broker gateway"]
    App["FriendPeanut.Application<br/>use cases, handlers, validators, ports (interfaces)"]
    Dom["FriendPeanut.Domain<br/>entities, invariants, value objects - pure rules only"]

    Api --> App
    Api --> Infra
    Infra --> App
    App --> Dom
```

Why this shape? **Dependencies point inward.** The Domain (business rules) knows nothing about databases, HTTP, or vendors, so rules stay testable and portable. The Application defines *what* the system does (ports = interfaces to the outside world). Infrastructure provides the *real* implementations (PostgreSQL, tokens, workers). The Api is a thin shell: it receives HTTP requests, checks authentication/authorization, calls a handler, and returns a result — it contains **no business logic**. (CHARTER §3; ARCH §3)

**Dependency rules (enforced by tests, see §4):**

1. `Domain` → nothing. No packages, no project references.
2. `Application` → `Domain` only.
3. `Infrastructure` → `Application` (Domain is reached *through* Application; the spec's chain is "Domain ← Application ← Infrastructure" — a direct Infrastructure→Domain reference is not required).
4. `Api` → `Application` + `Infrastructure`.
5. No cycles, no unapproved packages in production projects.

*Friend Peanut example:* "issue 100 kg from warehouse RM to Factory 1" is a business rule living in Domain/Application. Whether it is persisted in PostgreSQL or published as a SignalR hint is Infrastructure's problem — the rule itself never changes.

---

## 3. Phases S0–S10

Each phase below follows the same pattern: **purpose → main deliverables → who owns what → key concepts → how we verify → what to understand before calling it complete.** Sources: `SPRINT_PLAN.md` (per-phase tables), `requirements.json` (requirement IDs/states), Emad `WORK_PACKAGE.md` §4.

### S0 — Baseline, decisions and architecture ✅ (Emad scope, pending Mayar's review)

**Purpose:** prove the foundation is sound *before* business features exist, and write down every decision that later phases depend on. Cheap to fix now, expensive later.

**Emad's deliverables (all present in this repo):**
- Four-project backend skeleton + `global.json` pinning .NET SDK 10.0.400 (`src/backend/`)
- Architecture tests (T-01) — 7 tests, all passing
- `docs/contracts/CONVENTIONS.md` — wire conventions (see §4.2)
- `docs/architecture/IDENTITY_PROTOCOL.md` — login/MFA/session/device design
- `docs/architecture/OPERATIONS_PROTOCOL.md` — broker/endpoint-agent protocol design
- `docs/engineering/MIGRATION_POLICY.md` — who owns schema changes and how they roll out
- `docs/decisions/S0-0001-explicit-handlers.md` — "explicit handlers, no mediator library" (selected; **Mayar's review pending**)

**Other people's S0 work (dependencies, 🔨 not in this repo):** Ayman's Flutter toolchain spike; Shahanda's source-view mapping; Yara's item/run mapping; Mayar's finance decision worksheet; **Yousef's site inventory** (actual server disks, router, subnet — several later designs depend on these facts); Mohamed's AI runtime plan.

**Key concepts:** dependency rules (§2), contract freezing (§4.2), "a decision is only real when written down" (see Glossary: *decision record*).

**Verification:** clean build (0 warnings/errors) + architecture tests 7/7 — actually run this session. Exit review verdict: **PASS WITH BLOCKERS** (blockers = Mayar's review, the initial Git commit, Yousef's inventory for ops capabilities).

**Understand before complete:** why Domain must not reference anything; that a *protocol/incident* of "we chose X" is only safe once the reviewer diagrams it; and that S0 being "done" for Emad ≠ the whole team S0 gate being accepted.

### S1 — Identity and the installed-app foundation 🔨

**Purpose/business value:** nobody can use any feature until login is trustworthy. S1 delivers secure sign-in (password + MFA + lockout), session rotation, device enrollment, and "you may see exactly these warehouses" scoping — the foundation every later permission depends on.

**Deliverables (Emad backend):** AUTH-01…06, PLT-02/03/06/08 backend halves; `/me/bootstrap` (client loads its effective scopes at startup). Ayman/Shahanda deliver the Flutter login/MFA screens and secure storage. Yousef hardens local TLS/service identity.

**Key concepts:** refresh-token *families* (§4.3), step-up MFA, empty scope = no access.

**Verification:** real Windows client logs in → MFA → scoped bootstrap; bad/expired/revoked cases fail; no secrets in logs (T-03…T-05).

**Understand before complete:** a session being *revoked* must kill access everywhere — HTTP, caches, and live SignalR connections — not just at next login.

### S2 — Reference data, live updates, support observability 🔨

**Purpose:** the fixed business vocabulary (6 warehouses, 3 factories, 54 catalog items, 21 production runs — Yara) plus live refresh (SignalR hints + outbox) and the first support views (fleet health, central logs).

**Emad:** outbox/hub, remote eligibility (AUTH-07), user/grant admin (AUTH-08), telemetry batch/ACK + log query APIs (SUP-01…03), heartbeat/fleet projections.

**Key concepts:** *outbox pattern* (Glossary), at-least-once delivery, authoritative resync after reconnect — the server re-checks permissions on every read; a SignalR hint is only a "please refresh" nudge, never data you trust.

**Verification:** two devices converge after disconnect/reconnect without double-applying (T-23); offline telemetry uploads once per sequence with missing/overflow visible (T-24).

### S3 — Inventory kernel and first business slice 🔨

**Purpose/business value:** the heart of the company — stock documents with atomic posting. A confirmation either fully commits (stock + journal + audit + outbox, one transaction) or fully rolls back.

**Emad:** transaction/idempotency infrastructure and schema coordination; reviews Yara's kernel. **Yara:** posting kernel, ordered locks, ledger/balances, confirmation, reversals.

**Key concepts:** *idempotency* (retrying safely yields one result), ordered locking (deadlock prevention), gross-issue validation (**example:** 100 units issued while 80 return with only 20 available must *fail* — checking the net 20 would be the old prototype's bug).

**Verification (real PostgreSQL):** `0.750 L` preserved exactly; two requests racing for the last stock — only eligible one succeeds; injected journal failure leaves zero partial effects (T-08…T-12). Excel-style demo data is never accepted as proof.

### S4 — Manufacturing 🔨

**Purpose:** production orders for the 3 factories (sorting/peeling/cracking + external customer runs), with mass reconciliation (`outputs ≤ inputs`; Factory 1 waste item MZ-012 vs. Factory 2/3 recorded loss).

**Emad:** event/permission infrastructure integration + migration review. **Yara:** all run families.

**Verification:** representative internal/re-sort/external run per factory; completion retry creates exactly one stock effect (T-15).

### S5 — Agriculture, contractors and transport 🔨

**Purpose:** seasons/bayfts, eight entry types, labor advances/closures, vehicles/trips and payouts — all posting through the same stock kernel, no parallel money.

**Emad:** shared identity/job/audit integration; reviews the generated-operation actor boundary (no `sys()` permission bypass).

**Verification:** pending labor rate shows *PendingRate*, never a fabricated zero; payout can't double-count as expense (T-16). **Owner insight:** "unknown yet" is a legitimate, explicit state in this system — invented numbers are treated as defects.

### S6 — Finance and partner accounting 🔨

**Purpose:** accounts/periods, openings, receipts/payments, balanced journals, settlements, partner capital — with accountant-approved policies. Anything policy-dependent (profit, valuation, FX gains) returns `POLICY_PENDING` until the accountant accepts the rule. (Mayar owns; Emad: revocation + protected audit integration.)

**Verification:** opening batch reconciles to accepted source totals; unbalanced/dual-side journal lines cannot post; concurrent settlements can't over-allocate (T-17, T-18).

### S7 — Trade integration 🔨

**Purpose:** purchases/sales/returns end-to-end: draft → approve → storekeeper confirms *actual* quantities → stock + finance commit together.

**Key concept:** requested vs. approved vs. actual quantities stay distinct forever; a mismatch follows decision **D-03** (still ⛔ open — business decision) instead of silently rewriting the invoice.

**Verification:** journal/payment failure mid-confirmation rolls back *everything*; retry after a lost response yields one effect (T-11…T-13).

### S8 — Reports, exports, notifications, Friend AI 🔨

**Purpose:** dashboards/reports that agree with their drill-downs and exports; bounded async export jobs; notifications (⚠️ ownership conflict to resolve: registry vs. API contract — see S0 note); read-only AI over 14 scoped tools with grounded fallback.

**Emad:** notification/outbox plumbing, worker budgets, observability, access revocation. **Mayar/Mohamed:** reports + AI tools/model runtime.

**Verification:** screen/KPI/PDF totals agree under identical scope+filter; Arabic output correct; model outage leaves core app working; AI can never write or see out-of-scope data (T-19…T-22).

### S9 — Complete operations plane and release infrastructure 🔨

**Purpose:** the TechnicalSupport workspace can actually run the server: network changes with safe rollback, VPN admin, backups/restore drills, signed updates — all through typed durable jobs (SUP-04…12, OPS-01…04).

**Emad:** operations gateway/protocol, broker host + endpoint channel, backup/update job APIs, immutable operational audit. **Yousef:** privileged OS/VPN adapters, firewall/TLS hardening, rollback/reboot drills.

**Verification:** losing connectivity mid-change triggers autonomous rollback (incl. crash/reboot); tampered update rejected; isolated restore really recovers data (T-26…T-33). **Owner insight:** if the network is physically down, no app screen can fix it — local rescue is a designed path, not an afterthought (NETSEC §12).

### S10 — Legacy migration, site acceptance, handover 🔨

**Purpose:** import history from the old Access (`.mdb`) files safely, prove the real site works (15 PCs + approved remote devices), and hand over source, contracts, migrations, installers, runbooks, and training evidence.

**Emad:** release/contract/migration evidence bundle, import orchestration (extract→stage→validate→dry-run→reconcile→cutover; never direct balance inserts), operational handover coordination. **Yara/Mayar:** catalog/finance mappings and accepted totals.

**Verification:** duplicate archive copies don't double-import; measured RPO/RTO recorded (T-34, T-35); business/accountant/operations acceptance recorded per role (OPS-05…08).

**Proposed additions** (ADD-01…17: scanning, physical counts, push notifications, attachments, warm standby…) are 🔨 *conditional* — each activates only by decision; none is silently "missing baseline." (`06_PLANNING/PROPOSED_ADDITIONS.md`)

---

## 4. S0 in detail (what already exists in this repo)

### 4.1 The skeleton and dependency rules

Four empty-but-buildable projects under `src/backend/` (`FriendPeanut.sln`), plus one architecture test project under `tests/backend/`. Deliberately *empty*: no endpoints, database, auth, or business logic — S0 proves structure, S1+ fills it. *(How to verify: §5.)*

### 4.2 Contract conventions (`docs/contracts/CONVENTIONS.md`)

The "rules of the road" every future endpoint must obey, extracted verbatim from `API_AND_EVENT_CONTRACTS.md` — e.g.:

- Base path `/api/v1`; SignalR hub `/hubs/v1/changes`; camelCase JSON; UUIDs and decimals (`"0.750"`) as **strings**; aggregate `version` is a `bigint` sent as a string.
- Errors are RFC 9457 Problem Details with a stable machine `code` + Arabic `messageAr`; clients branch on `code`, never on English text.
- Every mutation carries `Idempotency-Key` + `If-Match`; pagination defaults 25 / max 100 with keyset cursors.
- Anything the spec doesn't decide is listed as **OPEN with an owner** — never filled with a plausible guess. (E.g. correlation header name; token lifetimes, OPEN O-2.)

*Why it matters:* conventions agreed now prevent every later team member inventing a slightly different format — the classic cause of "works on my screen, breaks on yours."

### 4.3 Identity protocol (`docs/architecture/IDENTITY_PROTOCOL.md`)

```mermaid
flowchart TD
    A["Login<br/>credentials + enrolled device proof"] --> B{"MFA enrolled?"}
    B -- yes --> C["MFA challenge<br/>one-time, expires, no replay"]
    B -- no --> D["Session issued"]
    C --> D
    D --> E["Access token<br/>short-lived bearer"]
    D --> F["Refresh token<br/>opaque, stored hashed, one-time rotation"]
    F -- "rotate on use" --> G["New refresh token<br/>old one marked replaced"]
    G -- "replay of old token detected" --> H["Whole token family revoked<br/>HTTP + live connections cut"]
    E --> I["Bootstrap: effective scopes<br/>from server, every session"]
```

Plain-language version: sign-in proves *who you are* (password), *second factor* (TOTP code), and *which device* (enrolled proof) as three separate checks. Refresh tokens rotate like a chain of one-time keys: each use issues the next and burns the previous; if an already-burned key reappears, we assume theft and revoke the **whole family** (all sessions descended from that login). Revoking a user/device/scope takes effect immediately because the server checks current session state, not just token signatures. Three profiles exist — BusinessAdmin, scoped BusinessUser, TechnicalSupport — and TechnicalSupport deliberately gets **no** implicit finance rights.

### 4.4 Operations protocol (`docs/architecture/OPERATIONS_PROTOCOL.md`)

```mermaid
flowchart TD
    P["Preview / plan<br/>typed diff + plan hash"] --> Q["Validate + authorize<br/>permission, step-up MFA, reason"]
    Q --> R["Queued<br/>durable job + audit"]
    R --> S["Broker arms rollback<br/>snapshot saved locally first"]
    S --> T["Applying<br/>allowlisted adapter only"]
    T --> U["Awaiting confirmation"]
    U -- "fresh probe via new path OK" --> V["Confirmed"]
    U -- "timeout or probe fails" --> W["RolledBack / RecoveryRequired"]
```

The safety idea: to change server networking from the app, the privileged broker first saves the old working configuration *locally*, applies the approved plan, then waits. If nobody can confirm through the new path in time, the broker **rolls itself back** — even if the API and VPN are unreachable, and even after a reboot. Arbitrary shell commands are impossible by design: only typed, allowlisted operations exist. What we *don't* know yet (site router model, VPN provider, IPC transport, timeouts) is marked OPEN with Yousef as owner — the protocol demands are fixed, the site facts are not invented.

### 4.5 Migration policy (`docs/engineering/MIGRATION_POLICY.md`)

Schema changes are *owned by domain authors* (Yara: stock; Mayar: finance; Emad: identity/platform) and *coordinated* by Emad into one sequence; changes touching shared tables are serialized. Every change is tested on a fresh database **and** on an upgrade from the previous release, against real PostgreSQL. Backups are taken and SQL inspected before anything touches the site; the API never auto-migrates at startup; problems are fixed forward, not by destructive rollback. *Why:* the database is the company's memory — an untested migration is the one bug that can destroy data rather than merely misbehave.

### 4.6 Architecture tests — the skeleton guards itself

Seven automated tests (`tests/backend/FriendPeanut.Architecture.Tests/`) parse the project files and fail the build if anyone: adds a package/reference to Domain, wires a forbidden project reference, creates a dependency cycle, adds a production package, or puts an endpoint into the Api host. See §5.3.

---

## 5. Testing: what it proves and how to run it

### 5.1 The testing pyramid for this project

```mermaid
flowchart TD
    A["Acceptance / E2E on real devices<br/>15 PCs, phones, VPN, rollback drills - S9/S10"] --> B["Integration tests<br/>real PostgreSQL: transactions, locks, migrations"]
    B --> C["API contract tests<br/>status codes, decimals-as-strings, Problem Details"]
    C --> D["Application/domain unit tests<br/>rules, validators, authorization decisions"]
    D --> E["Architecture tests<br/>dependency rules - run in seconds, every build"]
```

(Idealized shape; which layers exist today is in the table below. Source: CHARTER §8, ACCEPTANCE_AND_DELIVERY T-01…T-36, BACKEND §16.)

### 5.2 Test types: what, why, when

| Type | Verifies | Why it matters here | When appropriate |
|---|---|---|---|
| **Architecture tests** ✅ exist | Project dependency rules (Domain purity, no cycles/packages, empty Api) | Prevents slow erosion of the layering that makes everything else safe | Every build; whenever projects change |
| **Domain/application unit tests** 🔨 S1+ | Pure rules without DB/HTTP: e.g. `0.750 L` stays `0.750`; outputs ≤ inputs; empty scope denies | Fast regression net for business rules; cheap to run | Any pure logic |
| **Integration tests (real PostgreSQL)** 🔨 S2/S3+ | Transactions, locking, migrations, privilege limits | SQLite/InMemory cannot prove lock or rollback behavior; mocks hide the exact failures that corrupt stock | Anything touching persistence, concurrency, migrations |
| **API contract tests** 🔨 S1+ | Wire format: status codes, string decimals, Problem Details shape, permission metadata matches `CONVENTIONS.md` | The Flutter client is a separate codebase; contract drift = silent breakage | Every endpoint in its sprint |
| **Security tests** 🔨 S1/S2/S9 | IDOR (changing a URL ID gains nothing), refresh-reuse revocation, broker replay/injection, log redaction | Friend Peanut holds money/stock data and a privileged support plane; "logged-in user" ≠ "allowed" | Identity, authorization, broker, exports — always negative cases included |
| **Acceptance/E2E on real devices** 🔨 S9/S10 | Whole workflows on real Windows/phone/VPN/server hardware | Lab ≠ factory: NICs, reboots, offline LAN, phone backgrounding only exist in reality | Release gates (T-30…T-35) |

Guiding rule from the charter: *a green mock test is not evidence; a feature is complete only with its real-DB, real-client proof where relevant* (CHARTER §8; ACCEPTANCE §3 Definition of Done).

### 5.3 How to run tests in this repo today

From the repo root (`Emad_Branch`), with SDK 10.0.400 (pinned by `global.json`):

```powershell
dotnet build src/backend/FriendPeanut.sln     # compile everything
dotnet test  src/backend/FriendPeanut.sln      # run all tests in the solution
```

- **Passing** output ends with `Passed! - Failed: 0, Passed: 7` (current count) and build `0 Warning(s), 0 Error(s)`. ✅ This is the recorded S0 result.
- **Failing** output names the test and assertion (e.g. a new package reference in Domain fails `Production_projects_have_no_package_references`). Treat any failure as "the rule broke" — do not silence it by deleting the test; fix the structure or get a decision to change the rule.
- As later sprints add projects under `tests/backend/` (Domain/Application unit tests, PostgreSQL integration tests, API contract tests — planned layout in ARCH §2), `dotnet test src/backend/FriendPeanut.sln` picks them up once they're added to the solution; their paths are **TBD** until created — this guide will be updated then.

### 5.4 Reading a result like an owner

- **"Tests pass"** = the *checked* behaviors held, on *this* machine, today. It is never "the feature is proven everywhere" (CHARTER §6).
- **"Not run"** must stay visible as not-run. Any claim of success without a command actually executed is a defect in our process, not evidence.
- **One failing test with a clear name is good news**: it caught a rule violation cheaply, before it became a production incident.

---

## 6. Worked examples (Friend Peanut specifics)

1. **Decimal exactness.** A storekeeper confirms `0.750 L` received. JSON carries `"0.750"` (string), PostgreSQL stores `numeric(18,3)`, arithmetic is decimal. The prototype's `Math.round` behavior would have stored `1` — T-08 exists forever to prevent regression.
2. **Last-stock race.** Two sales try to issue the final 10 kg simultaneously in S3. Ordered locks + one transaction ⇒ exactly one succeeds; the loser gets a clean `409`, balances never go negative.
3. **Stolen refresh token.** Attacker replays yesterday's rotated token ⇒ server detects reuse, revokes the whole family, cuts live SignalR, forces re-login with MFA (T-04). The legitimate user re-authenticates; the attacker gains nothing durable.
4. **Network change gone wrong (S9).** Support applies a NIC change from the app; the connection drops before confirmation ⇒ broker's locally armed rollback restores the previous configuration without anyone touching the server room; the job ends `RolledBack` with the reason visible in support logs (T-27/T-28).
5. **Scope denial.** A BusinessUser scoped to warehouse RM requests warehouse PK data by editing the URL ⇒ `403` (or `404`), audit-logged, nothing leaked (AT-AUTH-05).

---

## 7. Glossary

| Term | Meaning in this project |
|---|---|
| **Aggregate** | A cluster of related objects treated as one unit (e.g. a document + its lines); changes validate inside it |
| **API contract / conventions** | The agreed wire rules (paths, formats, status codes) — see `CONVENTIONS.md` |
| **Append-only** | History rows are never edited/deleted; mistakes are corrected by new linked rows (reversals) |
| **Architecture test** | Automated test that fails when the *structure* breaks (a forbidden dependency), not when behavior does |
| **Blocker / OPEN item** | A decision or fact not yet supplied (e.g. site inventory); work depending on it waits — nothing is guessed |
| **Bootstrap** | The first client call after login that loads *effective* permissions/scopes from the server |
| **Clean Architecture** | Layering where dependencies point inward to pure business rules (see §2 diagram) |
| **Decision record** | A short written note of a choice, its basis, and its reviewer (see `docs/decisions/`) |
| **Domain / Application / Infrastructure / Api** | The four projects (§2) |
| **Expand/contract** | Migration style: add new shape first, move clients, then remove the old shape — keeps old clients working |
| **Handler (explicit)** | A feature's use-case class invoked directly; our S0 choice instead of a mediator library (Decision 0001) |
| **Idempotency** | Retrying the same operation (same key) returns the original result instead of applying twice |
| **Idempotency-Key / If-Match** | Headers: the first safely deduplicates retries; the second is an optimistic-concurrency version check (`412` when stale) |
| **MFA / TOTP** | Second login factor: time-based one-time code, single-use, expiring |
| **Outbox pattern** | Events are written to a DB table in the *same transaction* as the business change, then published by a worker — no lost or phantom events |
| **Ownership ring** | The review cycle (Emad→Yara→Mayar→Emad) guaranteeing nobody self-approves |
| **Port** | An interface in Application describing an outside capability (e.g. “send event”); Infrastructure implements it |
| **Problem Details** | Standard error JSON (RFC 9457) with machine `code` + Arabic message |
| **Refresh family** | The chain of rotated refresh tokens from one login; reuse anywhere revokes all of them |
| **Resource grant / scope** | An explicit permission for specific warehouses/factories/accounts; empty scope = access to nothing |
| **Rollback (broker)** | The broker autonomously restoring the previous network configuration when confirmation never arrives |
| **SignalR hint** | A lightweight “something changed, please refresh” push — never trusted as data itself |
| **Step-up MFA** | Re-proving MFA recently before a privileged action (e.g. broker jobs) |
| **TechnicalSupport profile** | Third access profile: full *operational* tooling, zero implicit business/finance rights |

---

## 8. Status ledger (update as phases land)

| Scope | Status |
|---|---|
| S0 skeleton + T-01 tests | ✅ Implemented & verified (build 0/0, tests 7/7) |
| S0 design docs (conventions/identity/operations/migration) | ✅ Written & traceability-checked; ⛔ acceptance pending **Mayar's review** |
| Decision 0001 (explicit handlers) | 🔨 Selected; ⛔ Mayar review pending |
| Initial Git commit | ⛔ Not yet made (all files untracked) |
| Yousef site inventory / capability matrix | ⛔ OPEN (blocks S9 capability claims) |
| D-03 discrepancy policy · D-07 RPO/RTO · O-2 token lifetimes | ⛔ DECISION_PENDING (owners in respective docs) |
| S1 / AUTH-01 login+lockout core | ✅ **Verified against real PostgreSQL 18.7** (2026-12-16): migration applied as `friendpeanut_migrator`; **14/14 integration tests pass** (persistence, uniqueness, lockout, audit atomicity, 10-way parallel failures → exact threshold, runtime-role denials, HTTP 400/401/204/429/500) on top of 31 unit/architecture tests |
| S1 / AUTH-03–08 identity platform | ✅ Sessions/refresh-rotation/bootstrap, profiles, scoped authorization, device enrollment lifecycle, remote-eligibility policy, and user/grant admin **verified over HTTP+PostgreSQL** (suite now 61/61 tests). ⛔ AUTH-02 MFA blocked on decision I-3 (TOTP parameters/secret protection); device-*proof* mechanism blocked on I-4 (gate stays fail-closed) — see `docs/engineering/AI_WORK_STATE.md` |
| S1/S2 Support control plane (SUP-01..12) | ✅ Fleet/heartbeats, telemetry ingest+dedup+ACK, log query, diagnostic bundles, network previews/capabilities, backup/release **records**, operations state machine **verified on real PostgreSQL** (suite now 77/77). ⛔ Broker/adapter execution, VPN provider, backup execution, and release apply remain blocked on Yousef's site inventory/adapters and AUTH-02 step-up — gateways fail truthfully (`OPERATIONS_ADAPTER_UNAVAILABLE`, `STEP_UP_REQUIRED`) instead of simulating success. See `docs/engineering/SUP_TRACEABILITY.md` |
| S2 realtime (PLT-04) | 🚀 SignalR hub `/hubs/v1/changes` + durable outbox publisher (leased batches, backoff, dead-letter) implemented and PG-verified — see `ASSIGNMENT_RECONCILIATION.md` for the full 36-requirement ledger (7 VERIFIED · 18 IMPLEMENTED · 11 BLOCKED) |
| S2–S10 (rest) | 🔨 Planned per `SPRINT_PLAN.md`; not implemented |

*Last verified by execution:* `dotnet build` → 0 warnings/0 errors; `dotnet test` → 7/7 passed (recorded at S0 exit review). Update this line whenever that changes.
