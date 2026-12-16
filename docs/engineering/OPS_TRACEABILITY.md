# OPS-01..08 Requirement Traceability Matrix (Operations stage)

One row per original requirement ID. Statuses: `NOT STARTED / IN PROGRESS /
BLOCKED / IMPLEMENTED / VERIFIED`. Sources: `PERSON_EMAD/01_SHARED/SCOPE_AND_OWNERSHIP.md`
(OPS section), `API_AND_EVENT_CONTRACTS.md` §§1,3,6, `DATA_MODEL_AND_INTEGRITY.md` §§7–9,
`02_TEAM_SPECIFICATIONS/NETWORK_SECURITY/SPECIFICATION.md`.

| ID | Acceptance criterion (short) | Implementation evidence | Test evidence | Status |
|---|---|---|---|---|
| OPS-01 | Signed Windows installer, service prerequisites, approved server identity config; fresh LAN install without downloads | Backend readiness: `/health/live`, `/health/ready` (database-checked), bootstrap compatibility block, fail-fast deployment config (`Program.cs`) | PG HTTP `Health_live_and_ready_reflect_database` | **BLOCKED** (installer/signing = Ayman + Yousef; backend readiness IMPLEMENTED) |
| OPS-02 | Mobile packaging with protected endpoint/device enrollment; approved phone completes VPN+MFA+app | Server side exists: device enrollment lifecycle (AUTH-06), remote-eligibility policy (AUTH-07) | Enrollment HTTP tests (IdentityPlatformHttpTests) | **BLOCKED** (Flutter packaging = Ayman; MFA = AUTH-02) |
| OPS-03 | Windows Server deployment: service identities, IIS/TLS, local DB, broker, auto-start; restart without interactive login | `/health/live` + `/health/ready`; localhost-only PostgreSQL verified; no auto-migration at startup | PG HTTP health test; service restart proven during PG setup | **IMPLEMENTED** (site deployment execution BLOCKED — inventory Yousef O-P5) |
| OPS-04 | Three people + approved devices only; app vs maintenance paths separated; public scan cannot reach | AUTH-07 `RemoteEligible` flag + `RemoteEligibilityPolicy`; PostgreSQL bound to loopback only (`listen_addresses='localhost'`, verified no LAN listener) | Unit policy matrix; PG listener verification in setup evidence | **IMPLEMENTED** (real VPN verification BLOCKED — Yousef O-P7) |
| OPS-05 | Legacy extraction: authoritative Access copies identified, schema inspected, Arabic/currency/date mapping; duplicate archive copies must not duplicate rows | Import batches/staging with source-key dedup + row hashes (`LegacyImportService`, `import_*` tables); `ILegacySourceExtractor` fail-closed | Unit flow test (dedup/validate) + PG HTTP import flow; extract endpoint asserts 503 unavailable | **IMPLEMENTED** (extraction execution BLOCKED — Access provider/authoritative copies unavailable) |
| OPS-06 | Dry-run mappings, discrepancy reporting, accepted totals, controlled cutover with rollback evidence | Reconciliation reports (expected vs staged decimal totals), acceptance gate (clean report required), cutover-ready state | Unit + PG HTTP: mismatch→409 accept-blocked, clean→accept→cutover-ready | **IMPLEMENTED** (domain posting/cutover execution BLOCKED — Yara/Mayar openings) |
| OPS-07 | Recovery/capacity drill: measured RPO/RTO/capacity vs accepted targets | `GET /support/capacity` (live DB size + table counts); operator-attested backup/drill records with measured duration/RPO fields | PG HTTP capacity + backup/drill record tests | **IMPLEMENTED** (timed restore execution BLOCKED — backup tooling/D-07 undecided) |
| OPS-08 | Training + release handover: source, contracts, migrations, installers, guide, evidence | This matrix + `AI_WORK_STATE.md` + learning guide + runbook facts in docs/engineering | Stage test evidence recorded in AI_WORK_STATE | **IMPLEMENTED** (training/installer handover BLOCKED — people/Ayman/Yousef) |

Dependencies reused: AUTH-03 sessions, AUTH-05 evaluator, SUP jobs/audit/telemetry reads.
External blockers: Yousef site inventory/broker/IPC/VPN (O-P2, O-P5..O-P7), D-07 backup
targets (O-P8), AUTH-02 step-up (I-3, gates SUP-05/06/08/10 execution), Ayman Flutter
installer/mobile packaging (OPS-01/02), Yara/Mayar domain posting for cutover (OPS-06).
