# Architectural & Engineering Decisions

This document records the architectural choices, resolved ambiguities, trade-offs, and alternatives considered for the **Training Institute Management & Financial Collection System**.

---

## 1. Monetary Representation & Discount Rounding
- **Decision**: Represent and calculate all monetary values (course fees, discounts, payable totals, payments, reversals, and dues) as 64-bit signed integers (`long` in C#, `BIGINT` in PostgreSQL) denominated in whole BDT (Taka). Only `discount_percentage` uses `decimal` (`NUMERIC(5,2)` in PostgreSQL, validated to `0`–`100` with at most 2 decimal places). Discount calculation computes `totalCourseFee * discountPercentage / 100m` and rounds using `MidpointRounding.AwayFromZero`.
- **Alternatives Considered**:
  - Using `decimal(18,2)` for money: introduces fractional taka that violates the BDT integer rule.
  - Using `MidpointRounding.ToEven` (banker's rounding): would round `87.5` to `88` but `86.5` to `86`, violating the explicit rule (`87.5 -> 88`, standard half-up away from zero).
- **Rationale**: Eliminates floating-point precision errors and guarantees deterministic integer BDT totals across frontend preview, backend API, and database storage.

## 2. Course-Wise Discount Allocation
- **Decision**: Calculate the authoritative `discount_amount` at the admission level first (`Round(totalCourseFee * discountPercentage / 100m, AwayFromZero)`), then distribute that integer discount across selected `admission_courses` proportionally using the **largest-remainder (Hamilton) method**.
- **Alternatives Considered**: Rounding each course's discount independently, which can cause `SUM(course_discounts)` to drift from `total_discount` by ±1–2 BDT.
- **Rationale**: Guarantees `SUM(admission_courses.allocated_discount) == admissions.discount_amount` and `SUM(admission_courses.net_payable) == admissions.total_payable` at all times.

## 3. Database Schema: `students` vs `admissions` & Course Scoping
- **Decision**: Maintain separate normalized `students` and `admissions` tables (`admissions.student_id` unique in MVP) and link `programs` and `courses` via `program_courses` (`program_courses.course_id` unique).
- **Alternatives Considered**:
  - Merging `students` and `admissions` into one table: mixes personal identity with financial contract snapshots.
  - Sharing a single `courses` row across multiple programs: `PATCH /courses/{courseId}` does not pass a `programId`, so sharing courses would silently alter fees in other programs.
- **Rationale**: Preserves clean domain boundaries while ensuring `PATCH /courses/{courseId}` safely affects only its owning program's future admissions.

## 4. Immutable Admission Pricing Snapshots
- **Decision**: Copy `course_name_snapshot`, `original_fee`, `allocated_discount`, and `net_payable` into `admission_courses`, along with `total_course_fee`, `discount_percentage`, `discount_amount`, and `total_payable` into `admissions` at enrollment time.
- **Alternatives Considered**: Recording a `course_price_history` table and reconstructing admission totals dynamically from timestamps.
- **Rationale**: Explicit snapshots prevent historical drift, simplify auditing, and enable fast indexed reporting without temporal joins.

## 5. 10-Digit Receipt Number Format & Allocation Strategy
- **Decision**: Use a fixed 10-digit string (`CHAR(10)`) formatted as `BBBSSSSSSS`:
  - `BBB`: 3-digit zero-padded branch code (`001`–`999`) stored on `branches.code`.
  - `SSSSSSS`: 7-digit zero-padded sequential counter per branch (`0000001`–`9999999`).
  - Allocated atomically inside the payment transaction via `UPDATE branch_receipt_sequences SET last_sequence = last_sequence + 1 WHERE branch_id = @branchId RETURNING last_sequence` **only after** all validations (amount, due, idempotency, timestamp) pass.
- **Alternatives Considered**:
  - PostgreSQL native `SEQUENCE` (`nextval`): `nextval` does not roll back when a transaction aborts or fails validation, leaving gaps in receipt numbers.
  - `SELECT MAX(receipt_number) + 1`: susceptible to race conditions and duplicate key violations under concurrent requests.
  - In-memory atomic counters: fail across multiple backend instances and lose state on restart.
- **Rationale**: Row-level locking on `branch_receipt_sequences` inside the same PostgreSQL ACID transaction guarantees zero duplicates, strict per-branch sequence, zero gaps on failed payments, and horizontal multi-instance safety.

## 6. Payment & Reversal Concurrency Strategy
- **Decision**: Execute payments and reversals inside PostgreSQL `READ COMMITTED` transactions using pessimistic row-level locking (`SELECT ... FOR UPDATE`) in a deterministic lock hierarchy:
  1. `admissions` (by `admission_id`)
  2. `payments` (by `payment_id`, during reversal)
  3. `branch_receipt_sequences` (by `branch_id`, at the end of payment creation)
  Enforced further by `UNIQUE (payment_id)` on `payment_reversals`.
- **Alternatives Considered**:
  - `SERIALIZABLE` isolation: requires application-level retry loops on serialization conflicts.
  - Optimistic concurrency (`xmin` / version column on `admissions`): requires updating `admissions` on every payment or retrying under load.
  - Application-level `SemaphoreSlim` / `lock`: breaks across multiple backend instances.
- **Rationale**: Locking the target `admissions` row serializes concurrent cashiers for the *same* student without blocking cashiers serving *other* students, eliminates deadlocks via fixed lock ordering, and requires no retry loops.

## 7. Payment Reversal Strategy
- **Decision**: Payments are append-only and never modified or deleted. Reversals insert a new row into `payment_reversals` referencing `payment_id` (unique) and `original_branch_id` (copied from `payments.branch_id`), with a mandatory non-empty `reason`. Duplicate reversal attempts return HTTP `409 Conflict`.
- **Alternatives Considered**: Adding `is_reversed` / `reversal_reason` columns to `payments`.
- **Rationale**: Keeping `payments` immutable preserves ledger integrity and cleanly separates the `received_at` cash-in event from the `reversed_at` cash-out event across different Bangladesh calendar dates.

## 8. Duplicate Click & Idempotency Strategy
- **Decision**:
  - **Backend**: Require/support an `Idempotency-Key` HTTP header on `POST /students/{studentId}/payments` and `POST /payments/{paymentId}/reversal`. Checked inside the locked transaction against `idempotency_records` (`UNIQUE (idempotency_key, operation, resource_id)`), storing SHA-256 `request_hash`, HTTP status code, and JSON response body. Replaying the same key with the same payload returns the original response; reusing the key with a different payload returns `409 Conflict`.
  - **Frontend**: Disable submit buttons while `isPending` is active, guard submission with a synchronous `useRef` flag, and reuse the same `Idempotency-Key` across accidental rapid retries of the same form submission (resetting the key only when inputs change or a new modal/transaction begins).
- **Alternatives Considered**: Frontend button disabling alone (bypassed by network retries or concurrent tabs) or Redis-only idempotency (not atomic with the PostgreSQL commit).
- **Rationale**: Persisting idempotency records in the same PostgreSQL transaction guarantees exactly-once financial execution.

## 9. Redis Caching Strategy & Invalidation
- **Decision**: Cache only low-churn reference/catalog data using the Cache-Aside pattern:
  - `ti:v1:branches:all` (30-minute absolute TTL)
  - `ti:v1:programs:all` (15-minute absolute TTL)
  Invalidate synchronously after commit on `POST /branches`, `POST /programs`, `POST /programs/{programId}/courses`, and `PATCH /courses/{courseId}`. On transient Redis failures, log a warning and fall back to PostgreSQL.
- **Never Cached**: Student due balances, payment/reversal histories, receipt sequences, Daily Collection Reports, and Branch Due Reports.
- **Alternatives Considered**: Short-TTL caching of student lists or collection reports.
- **Rationale**: Financial balances and reports must never return stale data under concurrent transactions. Caching branch/program catalogs absorbs read load on navigation and admission screens without risking financial inaccuracy.

## 10. Bangladesh Timezone (`Asia/Dhaka`, UTC+6) Handling
- **Decision**: Store all timestamps in PostgreSQL as UTC (`TIMESTAMPTZ`). Convert `YYYY-MM-DD` Bangladesh calendar dates to half-open UTC intervals `[startUtc, endUtc)` (`00:00:00 +06:00` inclusive to next day `00:00:00 +06:00` exclusive) in backend application code using `TimeZoneInfo` (`"Asia/Dhaka"` with `"Bangladesh Standard Time"` fallback) and an injectable `IBangladeshClock` wrapping `TimeProvider`. Reject any supplied `receivedAt` timestamp in the future (`> UtcNow`). Display all timestamps in the React UI using explicit `timeZone: 'Asia/Dhaka'`.
- **Alternatives Considered**: Storing local timestamps without offset or calling `AT TIME ZONE 'Asia/Dhaka'` inside SQL `WHERE` clauses.
- **Rationale**: Precomputing `[startUtc, endUtc)` in C# keeps queries 100% independent of server/DB/browser OS timezones and preserves B-tree index scans on `(branch_id, received_at)` and `(original_branch_id, reversed_at)`.

## 11. Collection Report & Branch Due Report Calculations
- **Decision**:
  - **Daily Collection Report**: Aggregates `payments` where `branch_id = @branchId` and `received_at` falls in the Dhaka date's UTC window, and `payment_reversals` where `original_branch_id = @branchId` and `reversed_at` falls in the Dhaka date's UTC window. `NetCollection = TotalCollected - TotalReversed`.
  - **Branch Due Report (Bonus 1)**: Aggregates `admissions` admitted at `@branchId` (optionally filtered by `@programId`), subtracts non-reversed payments (`payments` without matching `payment_reversals`), excludes students with `due == 0`, and groups by program directly from PostgreSQL without caching.
- **Rationale**: Ensures cross-date and cross-branch reversals never mutate historical collection reports while keeping branch due reports strictly consistent under concurrent transactions.

## 12. Load Testing Approach (Bonus 2)
- **Decision**: Provide a modular **k6** script (`load-tests/admission-season.js`) exercising simultaneous multi-branch payments, same-student cashier contention, duplicate reversal storms, and high-volume read traffic (`GET /students`, `GET /programs`), paired with an automated post-test SQL/HTTP integrity audit verifying zero duplicate/skipped receipts, zero overpayments, zero negative dues, and exact collection/due report reconciliation.
