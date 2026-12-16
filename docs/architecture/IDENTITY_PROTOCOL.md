# Friend Peanut — Identity Protocol Design (S0-3)

**Status:** Design record, updated for AUTH-01 implementation (2026-12-16): §1's credential/lockout core is implemented and handler-test verified; device proof (AUTH-06), MFA challenge (AUTH-02), and session/token issuance (AUTH-03) remain blocked sub-parts behind the boundaries noted per section. See `docs/engineering/AI_WORK_STATE.md`.
**Sources:** `01_SHARED/API_AND_EVENT_CONTRACTS.md` §3 (cited "API §3"), `01_SHARED/DATA_MODEL_AND_INTEGRITY.md` §3 ("DATA §3"), `02_TEAM_SPECIFICATIONS/BACKEND/SPECIFICATION.md` §5 ("BACKEND §5"), `01_SHARED/SCOPE_AND_OWNERSHIP.md` AUTH-01…08, `01_SHARED/ENGINEERING_CHARTER.md` §§3,5,7 — all under `PERSON_EMAD/`. Conventions (status codes, Problem Details, decimals-as-strings, `/api/v1`) follow `docs/contracts/CONVENTIONS.md`.
**Owners:** backend identity implementation — **Emad** (all DATA §3 identity tables are Emad-owned); security/operations review and site evidence — **Yousef Hesham** (CHARTER §7: Yousef "additionally reviews identity, broker, remote access, log privacy, network and deployment changes").

## 1. Login and lockout (AUTH-01)

- `POST /auth/login`: credentials **plus enrolled device proof**; creates a challenge or a session; rate limits and account lockout apply. (API §3)
- Implementation basis: ASP.NET Core Identity `PasswordHasher` and lockout-capable sign-in; no public registration — account creation is administrative. (BACKEND §5)
- Account **active status, MFA challenge, device approval, session state, and remote eligibility are separate states** — none implies another. (BACKEND §5)
- Acceptance: bad/disabled accounts and expired challenges never acquire a session (AT-AUTH-01; T-03).
- **OPEN:** lockout thresholds/durations and rate-limit values are not specified. Owner: Emad (S0 configuration), Yousef security review. Do not invent numbers. **AUTH-01 implementation note:** values are bound from typed `AuthLoginOptions` (`Authentication:Login`) and validated at startup with no defaults — deployment must supply them; the fail-closed device-proof gate (AUTH-06/I-4) and the MFA branch (AUTH-02) are isolated behind ports, and AUTH-01 issues no session/token (AUTH-03).

## 2. MFA / TOTP and recovery (AUTH-02)

- `POST /auth/mfa/verify`: `challengeId` + OTP; **reused or expired challenge and OTP replay are rejected**. (API §3)
- MFA enrollment/recovery use a dedicated challenge; enrollment material is returned only to the authenticated subject in a protected response. `mfa_challenges`: subject/session, hash/encrypted secret as appropriate, purpose, expiry, consumed time; anti-replay constraints. (API §3; DATA §3)
- Password recovery: `POST /auth/password-resets` requires single-use proof and revokes affected sessions; `POST /auth/password-reset-requests` returns a generic response, verified recovery/admin workflow, **no demo bypass**. (API §3)
- A privileged-support session requires **recent step-up MFA** for sensitive operations. (API §3; SUP-11)
- Acceptance: reused OTP/challenge and unauthenticated demo reset fail (AT-AUTH-02).
- **OPEN:** TOTP parameters, step-up recency window, and the recovery proof channel are not specified. Owner: Emad (design), Yousef (review). Step-up recency also depends on OPEN O-2 timeouts (`CONVENTIONS.md` §10).

## 3. Token lifecycle (AUTH-03)

- **Access token:** short-lived bearer token. **Refresh token:** opaque, stored **only as a hash**, bound to session family + device. (BACKEND §5; DATA §3 `sessions`/`refresh_tokens`)
- Validation is **not signature-only**: current session/security/authorization versions are checked so deactivation, password reset, and scope removal take effect immediately — on HTTP **and on existing SignalR connections**. (BACKEND §5)
- `POST /auth/logout` revokes the current session; `/auth/logout-all` revokes all authorized sessions; both close affected hubs. (API §3)
- **OPEN O-2:** exact access/refresh/session lifetimes are S0-reviewed configuration, not specified values. Owner: Emad; Yousef reviews. Bearer token format/signing algorithm is likewise unspecified — **OPEN**, owner Emad with Yousef review; no algorithm is chosen here.

## 4. Refresh rotation, reuse detection, family revocation (AUTH-03)

- `POST /auth/refresh`: rotating opaque refresh token + device proof; **one-time rotation**; a token is usable once, then marked replaced. (API §3; BACKEND §5; DATA §3 `refresh_tokens` expiry/revoked/replaced state)
- **Reuse detection:** presenting an already-rotated/revoked refresh token is treated as theft — the **entire session family is revoked**, including affected live connections. (BACKEND §5; AT-AUTH-03; T-04)
- Credentials/auth responses are never persisted in the generic idempotency store. (API §1; `CONVENTIONS.md` §8)

## 5. Session and device enrollment/revocation (AUTH-06, AUTH-07)

- Enrollment: `POST /device-enrollments` creates a **short-lived** enrollment request with **no business access before approval**; approval/revocation via `POST /support/devices/{id}/approve|revoke` requires `support.devices.manage`. (API §3)
- Device identity: UUID, owner assignment, status, certificate public **fingerprint**/expiry, approval/revocation; fingerprint unique. Sessions bind to the enrolled device proof. (DATA §3; BACKEND §5)
- Revoking a device, deactivating an account, resetting a password, or removing scopes invalidates sessions/caches/live subscriptions (T-04).
- Remote eligibility (AUTH-07): only the **three individually designated people**, on approved devices, over an approved VPN path/identity. Trust actual TLS/device/proxy/provider evidence — never `X-Is-VPN`, arbitrary `deviceId`, user-controlled IP headers, or a private IP alone; a LAN-only account stays blocked remotely even on an approved device. (BACKEND §5; AT-AUTH-07; T-06)
- **Split:** Emad owns enrollment/session backend behavior (DATA §3). **Yousef owns** the VPN/provider evidence, device/VPN approval mechanics in the field, and real-device revocation tests (`WORK_PACKAGE.md` §6; SPRINT S1/S2 Yousef rows). VPN method (Tailscale vs WireGuard) is **OPEN — owner Yousef** (`NETWORK_SECURITY/SPECIFICATION.md` §2).

## 6. Roles, permissions, resource grants, profiles (AUTH-04, AUTH-05, AUTH-08)

- Three access profiles: **BusinessAdmin**, scoped **BusinessUser** (job-role grants), **TechnicalSupport**. Profiles are **not a hierarchy** — TechnicalSupport does not implicitly gain business/financial data; business rights need a separate explicit grant by the owner. (BACKEND §5; AT-AUTH-04)
- Authorization is evaluated **per command/read** against current permissions **and every affected resource**; empty scope grants nothing; changing URL IDs cannot expand access. (SCOPE AUTH-05; CHARTER §5)
- Permission naming: `resource.action` (e.g. `support.devices.manage`, `support.logs.read`, `stock.post`); each permission's required scope dimensions are declared in OpenAPI/security tests. (API §4)
- Storage: `users/roles/permissions/user_roles/role_permissions` (normalized login unique, active flag, authorization/security version) and `resource_grants` (subject, dimension+ID, action; checked references; **no empty=all convention**) — all Emad-owned. (DATA §3)
- Admin surface: `/admin/users`, `/roles`, `/grants`, `/settings` (Emad) with explicit manage permissions and versioned policy changes. (API §4)
- **Protected bootstrap of the first admin:** the initial BusinessAdmin is created by a **one-use local commissioning workflow**, never a hardcoded shipped password. (BACKEND §5)
- **Last-owner safeguard:** user/grant administration (AUTH-08) must protect the last owner from removal/lockout; every privilege change is audited and invalidates affected caches/connections. (API §4; AT-AUTH-08) — exact safeguard mechanics are **OPEN**, owner Emad (Mayar reviews as Backend Lead).

## 7. Protected bootstrap (AUTH-03/PLT-03)

- `GET /me/bootstrap` returns user, effective permissions/scopes, session/device state, `serverTimeUtc`, season/periods, compatibility, and capabilities (example payload: API §3). Clients load effective scopes/capabilities from it; `GET/PATCH /me/preferences` is never a security authority. (API §3; PLT-03)
- Profile example shows `TechnicalSupport` with **empty business scopes** (`warehouseIds/factoryIds/financeAccountIds: []`) — consistent with §6: empty means none. (API §3)

## 8. Audit and security boundaries

- `audit_events`: actor type/user/session/device, action, target, redacted diff, `traceId`, server time; **append-only**; application roles cannot update/delete audit rows (separate maintenance identities own DDL/retention). (DATA §3)
- Every resource ID requires a server-side authorization decision: account, action, warehouse/factory/finance scope, current session, and approved device are **separate checks**. (CHARTER §5)
- Never log passwords, OTPs, JWTs, refresh tokens, enrollment secrets, private keys, or connection strings; client logs and authoritative business audit are separate stores. (CHARTER §5)
- Native bearer clients do not rely on CORS for access control; no wildcard cross-origin shortcut. (BACKEND §5)
- TechnicalSupport grants operational control only; it cannot erase audit or rewrite posted history, and does not inherit finance privileges. (BACKEND §5; CHARTER §5)

## 9. Unresolved decisions (summary)

| # | Decision | Owner | Source |
|---|---|---|---|
| O-2 | Access/refresh/session lifetimes; step-up MFA recency | Emad (S0), Yousef review | API §3; `CONVENTIONS.md` §10 |
| I-1 | Lockout thresholds, rate-limit values | Emad, Yousef review | AUTH-01 (unspecified) |
| I-2 | Bearer token format/signing algorithm | Emad, Yousef review | BACKEND §5 (unspecified) |
| I-3 | TOTP parameters; recovery proof channel; commissioning workflow mechanics | Emad, Yousef review | API §3; BACKEND §5 (unspecified) |
| I-4 | Device-proof mechanism beyond certificate fingerprint | Emad + Yousef | DATA §3; BACKEND §5 |
| I-5 | VPN method/provider (Tailscale vs WireGuard) | Yousef | NETWORK_SECURITY §2 |
| I-6 | Last-owner safeguard mechanics | Emad, Mayar review | API §4; AUTH-08 |
