# S0 Decision 0001 — Explicit Handlers (no mediator library)

- **Requirement:** PLT-01 (S0)
- **Status:** Adopted for the S0 skeleton; **pending independent review by Mayar (Backend Lead)**, who reviews Emad per `01_SHARED/ENGINEERING_CHARTER.md` §7. This record is not Mayar's approval.
- **Decision:** Application dispatch uses explicit handlers invoked directly. No mediator library (e.g. MediatR) is added to any project.

Basis: `02_TEAM_SPECIFICATIONS/BACKEND/SPECIFICATION.md` §3 — "Application dispatch may use a reviewed mediator package or explicit handlers; do not introduce a dependency or licensing assumption without recording it in S0." This file is that S0 recording. The skeleton contains no handlers yet; the choice constrains future feature work and must not be reversed by silently adding a package — a contract change requires peer review per the charter.
