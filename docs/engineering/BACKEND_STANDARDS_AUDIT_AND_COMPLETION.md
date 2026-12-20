# Backend Standards Audit & Honest Completion Status

## Verified Local `.NET 10` Results (Dec 20, 2026)
- `dotnet build src/backend/FriendPeanut.sln`: **succeeded** (0 errors across all 7 projects).
- `FriendPeanut.Application.Tests`: **129 passed, 0 failed, 1 skipped** (total 130).
- `FriendPeanut.Architecture.Tests`: **4 passed, 0 failed, 3 skipped** (total 7).
- `InitialCreate` migration dropped, recreated, and applied cleanly against local PostgreSQL `localhost:5432`.
- *Sandbox note:* The latest P0 edits below (`PermissionCatalog` policies on 16 controllers + `AtomicPostingKernel` running-balance fix + `AtomicPostingKernelTests.cs`) were statically checked here and still need a local `dotnet build && dotnet test` run.

## Completed in Latest Pass (P0 Security & Stock Kernel)
1. **Authorization policies enforced on non-Canonical controllers (§13)**: replaced bare `[Authorize]` with explicit `PermissionCatalog` policies on 16 controllers (`Accounts`, `OpeningBalances`, `TradeDocuments`, `Party`, `Inventory`, `StockDocuments`, `StockCount`, `Items`, `Lot`, `CostCenters`, `CategoryHierarchy`, `Attachment`, `AgriculturalWarehouse`, `Agriculture`, `Stages`, `StageInputs`).
2. **`AtomicPostingKernel.cs` hardened**: added empty-line guard, positive-quantity guard, and per-`(ItemId, WarehouseId, Lot)` running balance tracking across multi-line documents in both `PostDocumentAsync` and `ReverseDocumentAsync`.
3. **New unit test suite**: `AtomicPostingKernelTests.cs` covering `T-10` (100-in / 80-out -> 20), multi-line oversell rollback, and empty-line rejection.
4. **Line endings**: `.gitattributes` added at repo root.

## Previously Completed in This Branch
- Removed hardcoded DB passwords (`appsettings.json`, `FriendPeanutDbContextFactory.cs`, `TestWebApplicationFactory.cs`).
- Removed `.AddEnvironmentVariables()` (`CS1061`) and unused `MediatR 15.0.0`.
- Sanitized raw `ex.Message` leaks (`AiToolDispatcher`, `ReverseStockDocumentHandler`, `AddStockCountLineHandler`, `RecordSortingCostHandler`).
- Implemented real domain/handler logic for `CostCenter.Update`, `Lot.Description`, `Item.Approve`, `StockCountLine` / `StockCount.AddLine` / `Complete`, `ProductionOrder.AddCost`, `FinalizeStockCountHandler` variance-to-adjustment cycle, `AccountingTemplate.EnsureApproved()` (`FIN-09` gate), `ReceiveHarvestHandler`, `AllocateSettlementHandler`, `PostTradeDocumentHandler`, `PostCashDocumentHandler` double-entry `BalanceEffect`, `PostJournalHandler` balanced/positive check, `ReverseJournalHandler` offsetting `BalanceEffect`, and `AgriWorkUnit` zero-area validation.
- Fixed and enabled all **4** disabled `FriendPeanut.Application.Tests` files.

## Remaining Honestly Blocked / Unfinished Items
- **9 `.cs.disabled` integration test files** remain in `tests/backend/FriendPeanut.PostgreSql.IntegrationTests/` (requiring live PostgreSQL with `FP_PG_MIGRATOR_CONNECTION` / `FP_PG_APP_CONNECTION`).
- **3 skipped architecture tests** in `DomainDependencyTests.cs` remain skipped due to real structural/layering mismatches (`Application` still references EF Core via `IApplicationDbContext`, duplicated `DomainException` / `UnitOfWork` / `User` vs `AppUser` / `UserSession` vs `AuthSession`, redundant `/src/tests`).
- **True DB-level row locking (`SELECT ... FOR UPDATE`) & `IIdempotencyStore` wiring** in `AtomicPostingKernel` and **`StubStockRequestPort` replacement** in `PostTradeDocumentHandler` (`TRD-07` / `T-09` / `T-12`) still require Infrastructure/EF updates.
- **Lot tracking on `StockDocumentLine`**: `AtomicPostingKernel` still uses `"DEFAULT"` until `StockDocumentLine.LotId`/`LotNumber` is added and migrated.
- **Missing feature scope / external blockers**: `MFG-04` (peeling), `MFG-05` (cracking), `MFG-07` (external production), real PDF/XLSX export, `AUTH-02` (MFA/TOTP), `AUTH-06` (device proof), `FIN-05` (FX transfer rules), `FIN-09` (official template sign-off), `D-07` (backup tooling), `O-P2`/`O-P5..P8` (OS/broker adapters), `AI-02` (Ollama runtime), and Appendix A real catalog seed data.

## Pass 5 (Dec 20, 2026) — NOT built or tested (no .NET SDK in the editing sandbox)
Run `dotnet build && dotnet test` before relying on any item below.
- Peeling, cracking and external-production handlers are now registered (DI) and exposed on `ManufacturingController`.
- `ItemAliasController.Search` now requires `stock.view`.
- `AtomicPostingKernel` joins an ambient transaction (`IUnitOfWork.HasActiveTransaction`) instead of opening a nested one, which the registered `UnitOfWork` rejected.
- Sorting atomic posting: generated stock documents are now `Approved` before posting (the kernel rejected `Draft`), early returns roll back, and `ex.Message` is no longer returned.
- New `ProductionStockPoster`: peeling and cracking now create issue/receipt documents per warehouse and post them through the kernel; losses never become stock. External production stays stock-neutral (MFG-07).
- `EfStockRequestPort` no longer commits inside approval; `EcdsaDeviceProofVerifier` catches only malformed-input exceptions; production handlers log unexpected failures.
- Tests added: `ProductionStockPosterTests` (7).
Still open: lot tracking + row locking + idempotency in the kernel, run-definition path checks and unit-dimension checks (MFG-04/05/07), MFA/TOTP and device-proof wiring, FX rules, PDF/XLSX/Ollama wiring, coarse permissions, disabled PG tests, skipped architecture tests, real catalog seed, and the many Yara/Mayar requirements not yet started.

## Pass 6 (Dec 20, 2026) — blind implementation, NOT built or tested
Written without a .NET SDK at the owner's request; every item below is IMPLEMENTED_NOT_VERIFIED until `dotnet build && dotnet test` passes.

**Database change required (run locally, review the SQL before applying):**
`dotnet ef migrations add StockDocumentLineLot --project src/backend/FriendPeanut.Infrastructure --startup-project src/backend/FriendPeanut.Api`
(adds `stock_document_lines.LotNumber`, default `DEFAULT`). No hand-written migration was added so the model snapshot stays authoritative.

| Requirement | Change | Tests |
|---|---|---|
| INV-02/03, T-09 | Kernel is lot-aware: balances and ledger entries use `StockDocumentLine.LotNumber` (default `DEFAULT`). | `AtomicPostingKernelLotAndLockTests` |
| INV-03, T-11 | Kernel takes transaction-scoped Postgres advisory locks over distinct item/warehouse/lot keys in canonical order before reading balances (`IStockRepository.LockStockKeysAsync`). Reversal does the same. No locks are held across HTTP/AI/file work. | same |
| CAT-01/02 | `FixedCatalog` (generated from `LATEST_CATALOG_AND_RUNS.md`): 6 warehouses, 54 items, 9 retired codes. `DatabaseSeeder` now seeds exactly these (idempotent by code), plus F1-F3 and the BAG/ROLL/PACK units as non-convertible dimensions. Fabricated seed data and dead `MasterDataSeeder` removed. | `FixedCatalogAndRunPathTests` |
| CAT-06, MFG-04/05/07 | `FixedRunCatalog` (21 runs: 10/5/6) and `RunPathValidator`; `RunPathGuard` resolves item ids to codes. Peeling, cracking and external-production handlers accept an optional `RunCode` and, when the guard is registered (always, via DI), require it and reject wrong factory, disallowed inputs/outputs, non-mass units, and external/internal mix-ups. | same |

**Known limitations (explicit, not hidden):**
- Run definitions are code-resident reference data, not yet versioned database rows (`RunDefinition` entity is unchanged and unused by validation). Versioned definitions (CAT-06 "new version, not retroactive mutation") remain open.
- Item-warehouse assignments (CAT-05), AW free-text additions (CAT-03) and alias seeding are not implemented.
- The seeded `admin` user has no credential; the production identity bootstrap still needs the deployment procedure.
- `ManufacturingService.GetFactoryWarehouse` still returns hardcoded GUIDs from the old fake seed and no longer matches seeded warehouses; it must be migrated to code-based lookup.
- Everything listed as open in Pass 5 and not named above is still open.
