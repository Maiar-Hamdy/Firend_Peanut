# Friend Peanut — Operations Protocol Design (S0-4)

**Status:** Design record only; no code, endpoints, commands, or migrations are created by this document.
**Sources:** `01_SHARED/API_AND_EVENT_CONTRACTS.md` §§6–7 ("API §6/§7"), `01_SHARED/ARCHITECTURE_AND_DATA_STRUCTURES.md` §§1,9 ("ARCH"), `01_SHARED/DATA_MODEL_AND_INTEGRITY.md` §7 ("DATA §7"), `01_SHARED/ENGINEERING_CHARTER.md` §5 ("CHARTER §5"), `02_TEAM_SPECIFICATIONS/NETWORK_SECURITY/SPECIFICATION.md` §§1–2,5–7,9 ("NETSEC"), Emad `WORK_PACKAGE.md` §§2–3,6 — all under `PERSON_EMAD/`. Wire conventions (status codes, `202` durable jobs, Problem Details, decimals-as-strings) follow `docs/contracts/CONVENTIONS.md`.

## 1. Components and responsibilities (confirmed)

| Component | Confirmed responsibility | Source |
|---|---|---|
| **API (Emad)** | Accepts typed operations only; checks session/device, operation-specific permission + step-up MFA, target scope, plan validity; persists durable `OperationsJob` + immutable plan hash + audit; exposes state/redacted steps by authorized query; `202`-style durable-job semantics. Never runs as unrestricted Windows administrator. | API §6–7; NETSEC §6; CHARTER §5 |
| **Operations Broker (server-local privileged service)** | Independently verifies every request (below), snapshots configuration and arms rollback **locally** before applying, executes only allowlisted native adapters with typed validated arguments, records durable steps/observed config/rollback outcome, recovers autonomously after API loss, broker crash, or reboot. | API §7; NETSEC §§6–7; ARCH §9 |
| **Endpoint Agent (managed Windows endpoints only)** | Authenticated **outbound** channel to the API (no new inbound management port); proves enrolled asset identity, server job origin, nonce, and operation authorization; runs allowlisted local diagnostics/network adapter. The Flutter process alone provides app settings/diagnostics, not OS-level management. | ARCH §1; NETSEC §§3,6 |

Separate Windows service identities for API, broker, and endpoint agent; only required SCM/network/certificate rights; broker binaries/config signed and ACL-protected; normal Flutter process never permanently elevated. (NETSEC §6; ARCH §1)

## 2. Request/result protocol (confirmed fields)

**Request** (API §7): `jobId`, `operationType`, `targetAssetId`, `actorId`, `sessionId`, `permissionSnapshotVersion`, `configurationVersion`, `planHash`, `parameters` (**typed per operation**), `expiresAtUtc`, `nonce`, `signature`.

**Result** (API §7): `jobId`, `state`, `stepCode`, `observedConfigVersion`, `rollbackArmed`, `confirmationRequired`, `errorCode`, `traceId`, `startedAtUtc`, `completedAtUtc`. Secrets are referenced by protected handles, never returned; unknown schema/operation/provider capability is rejected.

**Versioning (confirmed only):** the protocol is a *versioned structured protocol* (NETSEC §6); version-bearing fields are `permissionSnapshotVersion`, `configurationVersion`, `observedConfigVersion`; API surfaces are `/api/v1` (`CONVENTIONS.md` §1). Protocol **version field format/numbering is not specified — OPEN O-P1**, owner Emad + Yousef.

## 3. Job lifecycle / state machine (confirmed)

`Draft -> Validated -> Queued -> Applying -> AwaitingConfirmation -> Confirmed`, with `Failed`, `Expired`, `RolledBack`, `RecoveryRequired`. (ARCH §9)

- API entry points (API §6): `POST /support/network/change-previews` (`support.network.plan`, typed desired config + expected observed version) → `POST /support/operations` (operation-specific permission + step-up) → `GET /support/operations/{id}` (durable state, redacted steps, rollback result) → `POST .../{id}/confirm` (nonce + observed-path proof, `support.network.apply` + job subject) / `POST .../{id}/cancel` (**only pre-apply states**, or explicit rollback command).
- Only one conflicting configuration job per asset may apply at a time; stale plans are rejected on version/plan-hash mismatch; cancel-during-apply means the defined rollback workflow, never killing a process mid-change. (NETSEC §7)
- Backup/restore, service restart, VPN apply, and release apply are **typed operation variants**; restores target an isolated environment by default. No endpoint accepts arbitrary commands or paths. (API §6)

## 4. Authentication, authorization, signature, nonce, expiry, allowlist (confirmed)

- **API side:** operation-specific permission + recent step-up MFA + operational reason + target authorization (SUP-11); every resource ID gets a server authorization decision (account, action, scope, session, device are separate checks; empty scope grants nothing). (API §6; CHARTER §5)
- **Broker side, independently verified:** channel identity, signer, schema, allowlist, expiry, target, nonce, and local policy. The broker **does not trust an arbitrary role string supplied in parameters**. (API §7)
- **Replay protection:** durable broker receipts + used-nonce store with unique job/nonce (DATA §7, Emad+Yousef). Unknown fields/operation/script/replayed job are rejected (NETSEC §9, T-26).
- **No shell surface:** prefer native Windows APIs or fixed wrappers with typed validated arguments; never concatenate user text into shell commands or accept script bodies; no remote shell, raw SQL console, user-supplied PowerShell, arbitrary URL fetch, or arbitrary file-path browser anywhere in the support workspace. (NETSEC §6; CHARTER §5)

## 5. Preview → snapshot → apply → verify → confirm, rollback (confirmed)

NETSEC §7 workflow: **Discover** (observed config/version + adapter capabilities) → **Plan** (validate, classify LAN/VPN/API/TLS impact, exact diff + plan hash + rollback profile) → **Preflight** (target/agent health, required rights, local recovery, trusted new endpoint/profile where identity changes) → **Arm recovery** (broker persists old configuration + confirmation deadline locally *before* applying; durable timer/state survives API loss, broker restart, and Windows reboot) → **Apply** (approved plan only; record each observed result; desired state is never reported as applied state) → **Probe** (expected reachability + new management path; a wrong-path cached session is insufficient) → **Confirm** (authorized fresh app probe returns job/nonce through the expected new path; broker marks confirmed and retires recovery state per policy) → **Rollback** (unconfirmed or failed probes → broker autonomously restores the prior supported profile and reports after connectivity returns; rollback failure persists `RecoveryRequired` with local rescue instructions).

Rollback state also lives in broker-protected local durable storage so recovery works while DB/API is unreachable. (DATA §7)

## 6. Audit and idempotency (confirmed)

- Immutable request + observed steps persisted (`operations_jobs`, `operations_job_steps`: nonce/signature/policy/target, durable state, lease, rollback/confirmation state — DATA §7, Emad-owned).
- Privileged actions audited with named actor/target/plan/result; recent MFA + reason required (SUP-11). Business audit cannot be erased in the support console; client diagnostics, operational events, and authoritative audit are separate stores. (NETSEC §8; DATA §3)
- Durable-job semantics per `CONVENTIONS.md` §4 (`202` + `jobId`, never fake success); nonce uniqueness is the broker-side replay/idempotency guard. (API §7; DATA §7)

## 7. Ownership boundaries

| Concern | Emad | Yousef Hesham |
|---|---|---|
| API support/operations endpoints, job gateway, plan hash, durable job/audit persistence | **Owns** (WORK_PACKAGE §§2–3) | Reviews |
| Broker host protocol implementation + Endpoint Agent outbound channel | **Owns host/orchestration** (WORK_PACKAGE §3.5) | Reviews |
| Privileged OS/VPN adapters, IPC/service/firewall hardening, recovery tests | Consumes via protocol | **Owns** (WORK_PACKAGE §6) |
| Site inventory, capability matrix, provider selection | Consumes evidence | **Owns** (NETSEC §1; SPRINT S0) |
| Broker receipts / used-nonce store | **Owns** (DATA §7) | Co-owns verification expectations |

## 8. Implementation choices NOT specified (must not be assumed)

| # | Item | Owner | Source |
|---|---|---|---|
| O-P1 | Protocol version field format/numbering | Emad + Yousef | NETSEC §6 ("versioned", unspecified) |
| O-P2 | IPC mechanism (authenticated server-local IPC is required; transport unnamed) | Yousef (IPC hardening), Emad | NETSEC §6; ARCH §1 |
| O-P3 | Signature algorithm / key protection mechanism | Emad + Yousef | API §7 (field named, scheme unspecified) |
| O-P4 | Confirmation/operational timeout values ("configurable and tested", no values) | Yousef + Emad | NETSEC §7 step 4 |
| O-P5 | Site inventory: OS edition, disks/SSD/UPS, router/switch/AP, subnet, DNS, CGNAT — blocks any capability claim | Yousef (S0) | NETSEC §1 |
| O-P6 | Per-target capability matrix (which settings are read/write-capable per asset/provider) | Yousef, after inventory | NETSEC §5 |
| O-P7 | VPN provider/method (Tailscale vs WireGuard) | Yousef | NETSEC §2 |
| O-P8 | RPO/RTO/retention for backup operations (D-07) | Business/owner decision | NETSEC §10 |

*Traceability check:* §§1–7 restate only API §§6–7, ARCH §§1/9, DATA §7, CHARTER §5, NETSEC §§1–3/5–7/9, and WORK_PACKAGE §§2–3/6. §8 lists every place those sources name a mechanism without specifying it. No OS command, VPN configuration, IPC transport, algorithm, or timeout value is asserted anywhere in this document.
