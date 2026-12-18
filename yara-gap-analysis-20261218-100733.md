# Yara's Scope Gap Analysis Report
**Generated:** 2026-12-18 10:07:33
**Branch:** feat/yara-complete-tasks

---

## 1. Inventory Kernel (INV) - CRITICAL (Gate S3)
*Requirement: Atomic Posting, Ledger, Balances, Availability, Locking, Reversal, Idempotency.*
- ✅ **StockDocument Entity**: Found in `FriendPeanut.Domain\Inventory`<br>
- ✅ **StockDocumentLine Entity**: Found in `FriendPeanut.Domain\Inventory`<br>
- ✅ **StockLedgerEntry Entity**: Found in `FriendPeanut.Domain\Inventory`<br>
- ✅ **StockBalance Entity**: Found in `FriendPeanut.Domain\Inventory`<br>
- 🔴 **Posting Kernel Service**: NOT FOUND (Critical Gap)<br>
- 🔴 **Stock Document Controller**: NOT FOUND (Critical Gap)<br>
- ✅ **Idempotency Integration**: Found in `FriendPeanut.Application`<br>

## 2. Catalog (CAT) - Gate S2
*Requirement: Items, Units, Warehouses, Factories, Categories, Cost Centers, Parties, Run Definitions.*
- ✅ **Item Entity**: Found<br>
- ✅ **Unit Entity**: Found<br>
- ✅ **Warehouse Entity**: Found<br>
- ✅ **Factory Entity**: Found<br>
- ✅ **Run Definition Entity**: Found<br>

## 3. Manufacturing (MFG) - Gate S4
*Requirement: Factory run families, mass reconciliation, waste/loss, external ownership, stock links.*
- ✅ **Production Order / Factory Run**: Found<br>
- ✅ **Waste / Loss Tracking**: Found<br>
- ✅ **Manufacturing Service**: Found<br>

## 4. Agriculture (AGR) - Gate S5
*Requirement: Seasons, Bayfts, Stages, Labor, Contractors, Trips, Stock links.*
- ✅ **Season / AgriSeason**: Found<br>
- ✅ **Bayft Entity**: Found<br>
- ✅ **Stage / AgriStage**: Found<br>
- 🔴 **Contractor / Labor**: NOT FOUND<br>
- ✅ **Trip / Transport**: Found<br>

## 5. Handoff Contracts (Rule: Contract + Implementation + Evidence)
*Requirement: Formal DTOs, interfaces, and documentation for other team members.*
- 🔴 **Finance Participant Hook (to Mayar)**: NOT FOUND (Handoff Gap)<br>
- ✅ **Stock DTOs (to Shahanda)**: Found<br>
- 🔴 **Read Projections (to Mohamed)**: NOT FOUND (Handoff Gap)<br>
- 🔴 **Idempotency/Outbox Ports (to Emad)**: NOT FOUND (Handoff Gap)<br>

## 6. Red Line Verification (Strict Prohibitions)
*These must be enforced in code and tests.*
- [ ] No direct balance modification (only via Posting Kernel).
- [ ] No accepting issue > available (even if receipt exists in same operation).
- [ ] No modifying/deleting posted history (only linked reversal).
- [ ] No rounding units to integers (decimal(18,4) enforced).
- [ ] No reactivating cancelled transfers/counts as baseline.

---
*Next Step: Review this report, identify the 🔴 gaps, and prioritize implementing the missing Inventory Kernel components first.*
