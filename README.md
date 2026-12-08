# Training Institute Management & Financial Collection System

**OnnoRokom Projukti Limited — Software Engineer Take-Home Assignment**

A production-minded, concurrency-safe Training Institute Management and Financial Collection System built with **ASP.NET Core Web API (.NET 10 LTS)**, **PostgreSQL**, **Redis**, and **React + TypeScript + Tailwind CSS**.

---

## 1. Project Overview

This system manages multi-branch operations for an IT training institute across Bangladesh:
- Multi-branch setup and active branch selection for cashier counters
- Training program and course catalog management with **immutable admission-time fee snapshots**
- Percentage-based admission discounts (`0–100%`, up to 2 decimal places) calculated in integer BDT using `MidpointRounding.AwayFromZero`
- Multi-installment payment collection at **any branch counter** with **gap-free 10-digit branch-identified receipt numbers**
- Append-only financial ledger with mandatory-reason **payment reversals** (`409 Conflict` on duplicate reversal)
- Bangladesh timezone (`Asia/Dhaka`, UTC+6) **Daily Collection Reports** and **Branch Due Reports Grouped by Program (Bonus 1)**
- Realistic **k6 load-testing suite (Bonus 2)**

---

## 2. Features

### Core Modules
1. **Branch Management**: Create branches (each assigned a unique 3-digit receipt code `001`–`999`), view branches, switch active branch from the global header dropdown.
2. **Program & Course Management**: Create programs with courses and fees, add courses to existing programs, update current course fees (existing admissions retain original fees, discounts, and dues).
3. **Student Admission**: Live BDT fee & discount calculation preview, multi-course selection, historical snapshot persistence, largest-remainder course-wise discount allocation.
4. **Student Management**: Searchable (name/mobile) & paginated student list; detailed student ledger showing course-wise fees, payments, reversals, and live outstanding due.
5. **Payment Collection**: Multi-installment payments from any branch counter, backend overpayment protection (`422`), rapid double-click idempotency (`Idempotency-Key`), PostgreSQL row-level concurrency locking (`FOR UPDATE`), printable 10-digit receipt modal.
6. **Payment Reversal**: Immutable payments, mandatory reversal reason, separate reversal record tied to original payment branch, due restoration, `409` on duplicate reversal.
7. **Daily Collection Report**: Branch + Bangladesh date (`YYYY-MM-DD`) filter showing collections, reversals, net collection, receipt numbers, and timestamps in `Asia/Dhaka`.

### Bonus Features
- **Bonus 1 — Branch Due Report Grouped by Program**: `GET /branches/{branchId}/dues?programId={programId}` and expandable program accordion UI excluding zero-due students.
- **Bonus 2 — Load Testing**: k6 script (`load-tests/admission-season.js`) + PostgreSQL invariant audit script (`load-tests/verify-invariants.sql`).

---

## 3. Technology Stack

- **Backend**: C#, ASP.NET Core Web API (`.NET 10.0 LTS`), Entity Framework Core 10, Npgsql, FluentValidation, Swashbuckle (Swagger/OpenAPI), Structured Console/JSON Logging
- **Database**: PostgreSQL (17/18)
- **Cache**: Redis 7 (`Microsoft.Extensions.Caching.StackExchangeRedis`)
- **Frontend**: React 19, TypeScript, Vite, Tailwind CSS v4, React Router, TanStack Query, React Hook Form, Zod, Axios
- **Testing**: xUnit, `WebApplicationFactory<Program>`, k6
- **Containers**: Docker, Docker Compose, Nginx

---

## 4. Architecture Overview

### Backend (`Clean Architecture` — 4 Projects)
- `TrainingInstitute.Domain`: Entities, domain exceptions (`400`, `404`, `409`, `422`), and pure `FinancialCalculator` (AwayFromZero rounding, largest-remainder allocation, 10-digit receipt formatting).
- `TrainingInstitute.Application`: Use-case services, DTOs, FluentValidation validators, and repository/cache/clock interfaces.
- `TrainingInstitute.Infrastructure`: `AppDbContext` with PostgreSQL `CHECK`/`UNIQUE` constraints, Npgsql row-level locking (`FOR UPDATE`), atomic branch receipt sequence allocation, Redis cache-aside with graceful fallback, and `BangladeshClock`.
- `TrainingInstitute.API`: Thin REST controllers, `ExceptionHandlingMiddleware` (`ProblemDetails`), CORS, Swagger, auto-migration on startup.

### Frontend
- `src/api`: Axios client + typed endpoint wrappers
- `src/context`: `BranchContext` (global branch dropdown state) & `ToastContext`
- `src/pages`: 7 dedicated screens (Dashboard, Setup, Admission, Student List, Student Details, Daily Collection Report, Branch Due Report)
- `src/components`: `ReceiptModal`, `ReversalDialog`, `ErrorBoundary`
- `src/schemas`: Zod validation schemas matching backend rules
- `src/utils`: Integer BDT preview math & `Asia/Dhaka` date/time formatters

For detailed rationale and alternatives considered, see [DECISIONS.md](DECISIONS.md).

---

## 5. Prerequisites

### Option A: Docker Compose (Recommended)
- Docker & Docker Compose v2+

### Option B: Local Manual Run
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`10.0.x`)
- [Node.js 22+](https://nodejs.org/) & npm
- PostgreSQL 16+ running on `localhost:5432`
- Redis 7+ running on `localhost:6379` (optional in dev; falls back to PostgreSQL if unavailable)
- [k6](https://k6.io/) (for Bonus 2 load testing)

---

## 6. Project Folder Structure

```text
.
├── .env.example
├── DECISIONS.md
├── README.md
├── docker-compose.yml
├── load-tests/
│   ├── admission-season.js
│   └── verify-invariants.sql
├── backend/
│   ├── Dockerfile
│   ├── TrainingInstitute.slnx
│   ├── src/
│   │   ├── TrainingInstitute.Domain/
│   │   ├── TrainingInstitute.Application/
│   │   ├── TrainingInstitute.Infrastructure/
│   │   └── TrainingInstitute.API/
│   └── tests/
│       ├── TrainingInstitute.UnitTests/
│       └── TrainingInstitute.IntegrationTests/
└── frontend/
    ├── Dockerfile
    ├── nginx.conf
    ├── package.json
    └── src/
```

---

## 7. Environment Variables

Copy `.env.example` to `.env` before running:

```bash
cp .env.example .env
```

| Variable | Description | Default |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | Runtime environment (`Development` / `Production`) | `Development` |
| `ASPNETCORE_URLS` | Backend listening URL | `http://+:8080` |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | `Host=localhost;Port=5432;Database=training_institute;Username=postgres;Password=postgres` |
| `ConnectionStrings__Redis` | Redis connection string | `localhost:6379,abortConnect=false` |
| `VITE_API_BASE_URL` | Backend base URL used by React frontend | `http://localhost:8080` |
| `POSTGRES_DB` / `POSTGRES_USER` / `POSTGRES_PASSWORD` | Docker Compose PostgreSQL initialization | `training_institute` / `postgres` / `postgres` |

---

## 8. PostgreSQL Configuration

- All monetary columns use `BIGINT` (integer BDT).
- All timestamps use `TIMESTAMPTZ` (UTC).
- Database-level constraints enforce `amount > 0`, `discount_percentage BETWEEN 0 AND 100`, `receipt_number ~ '^[0-9]{10}$'`, `UNIQUE (payment_id)` on `payment_reversals`, and `UNIQUE (idempotency_key, operation, resource_id)` on `idempotency_records`.

---

## 9. Redis Configuration

- **Cached Data**: `ti:v1:branches:all` (30 min TTL) and `ti:v1:programs:all` (15 min TTL).
- **Never Cached**: Student dues, admission balances, payment/reversal histories, receipt sequences, Daily Collection Reports, and Branch Due Reports.
- **Invalidation**: Synchronous key eviction immediately after `POST /branches`, `POST /programs`, `POST /programs/{id}/courses`, and `PATCH /courses/{courseId}`.

---

## 10. Docker Compose Setup

Start PostgreSQL, Redis, Backend API (`http://localhost:8080`), and Frontend (`http://localhost:5173`):

```bash
cp .env.example .env
docker compose up --build -d
```

Verify health:
- API Health: `http://localhost:8080/health`
- Swagger UI: `http://localhost:8080/swagger`
- React UI: `http://localhost:5173`

Stop services:
```bash
docker compose down
```

---

## 11. Database Migrations

The backend automatically applies pending EF Core migrations on startup (`Database:AutoMigrate=true`). To run migrations manually:

```bash
cd backend
dotnet ef database update --project src/TrainingInstitute.Infrastructure --startup-project src/TrainingInstitute.API
```

---

## 12. Backend Startup (Manual)

```bash
cd backend
set ASPNETCORE_URLS=http://localhost:8080
set ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=training_institute;Username=postgres;Password=postgres
set ConnectionStrings__Redis=localhost:6379,abortConnect=false
dotnet run --project src/TrainingInstitute.API
```

Swagger UI will be available at `http://localhost:8080/swagger`.

---

## 13. Frontend Startup (Manual)

```bash
cd frontend
npm install
set VITE_API_BASE_URL=http://localhost:8080
npm run dev
```

Frontend will be available at `http://localhost:5173`.

---

## 14. API Documentation

Interactive OpenAPI/Swagger documentation is hosted at `http://localhost:8080/swagger`.

| Method | Endpoint | Purpose |
|---|---|---|
| `POST` | `/branches` | Create branch + initialize receipt sequence |
| `GET` | `/branches` | List all branches (Redis cached) |
| `POST` | `/programs` | Create program with courses |
| `GET` | `/programs` | List programs, courses & current fees (Redis cached) |
| `POST` | `/programs/{programId}/courses` | Add courses to existing program |
| `PATCH` | `/courses/{courseId}` | Update current course fee |
| `POST` | `/students` | Create student admission with immutable fee snapshot |
| `GET` | `/students` | Search & paginate students with live payable/paid/due |
| `GET` | `/students/{studentId}` | Complete student financial ledger & histories |
| `POST` | `/students/{studentId}/payments` | Collect payment (`Idempotency-Key` supported) |
| `POST` | `/payments/{paymentId}/reversal` | Reverse payment (`Idempotency-Key` supported, `409` on duplicate) |
| `GET` | `/branches/{branchId}/collections?date=YYYY-MM-DD` | Daily collection report (`Asia/Dhaka` date) |
| `GET` | `/branches/{branchId}/dues?programId={programId}` | Bonus 1: Program-grouped branch due report |
| `GET` | `/branches/{branchId}/dashboard?date=YYYY-MM-DD` | Branch dashboard KPI summary |
| `GET` | `/health` | Service & PostgreSQL health probe |

---

## 15. Test Execution

### Unit Tests (Financial Math, Rounding, Dhaka Timezone, Validators)
```bash
cd backend
dotnet test tests/TrainingInstitute.UnitTests/TrainingInstitute.UnitTests.csproj
```

### Integration & Concurrency Tests (Requires PostgreSQL)
Set `TEST_POSTGRES_CONNECTION` to a PostgreSQL test database (do not point at production data):
```bash
cd backend
set TEST_POSTGRES_CONNECTION=Host=localhost;Port=5432;Database=training_institute_test;Username=postgres;Password=postgres
dotnet test tests/TrainingInstitute.IntegrationTests/TrainingInstitute.IntegrationTests.csproj
```

---

## 16. Load Test Execution (Bonus 2)

1. Ensure the backend API, PostgreSQL, and Redis are running at `http://localhost:8080`.
2. Run k6:
   ```bash
   k6 run -e API_BASE_URL=http://localhost:8080 load-tests/admission-season.js
   ```
   - **Virtual User Configuration**:
     - `same_student_contention`: 15 VUs × 2 iterations hitting a single 25,000 BDT student with 5,000 BDT payments
     - `concurrent_reversal_storm`: 10 VUs × 1 iteration simultaneously reversing the same payment
     - `multi_branch_payments`: 10 constant VUs for 15s across 20 students and 2 branches (including 15% intentional excess `422` attempts)
     - `high_volume_reads`: 15 constant VUs for 15s querying `/programs`, `/students`, `/collections`, and `/dues`
3. Verify database invariants after the run:
   ```bash
   psql -h localhost -U postgres -d training_institute -f load-tests/verify-invariants.sql
   ```

---

## 17. Actual Load-Test Results

**k6 Load-Test Status**: **Not yet executed** (`k6` and `docker` are not installed on the current Windows host).

**Executed & Verified Checks in Current Environment**:
- `backend` (`TrainingInstitute.slnx`): Built cleanly with 0 errors across all 6 projects (`.NET 10.0.402`).
- `TrainingInstitute.UnitTests`: **17/17 passed** (AwayFromZero rounding, Hamilton course discount allocation, 10-digit receipt formatting, `Asia/Dhaka` midnight boundary UTC conversion, FluentValidation rules).
- `TrainingInstitute.IntegrationTests`: **7/7 passed** against live **PostgreSQL 18** (`training_institute_test`):
  - Historical fee preservation across `PATCH /courses/{courseId}` updates
  - `422 Unprocessable Entity` on excess payment with zero skipped receipt numbers
  - Cross-branch payment & reversal accounting + `409 Conflict` on duplicate reversal
  - `Asia/Dhaka` (UTC+6) midnight boundary date grouping
  - Bonus 1 Branch Due Report grouped by program
  - 10-way concurrent payments on the same student (`3` succeeded, `7` rejected with `422`, sequential receipts `0010000001`–`0010000003`, `0` due)
  - 5-way rapid duplicate `Idempotency-Key` payment protection (processed once)
  - 8-way concurrent reversal storm (`1` succeeded, `7` rejected with `409 Conflict`)
- `frontend` (`tsc -b && vite build`): Built cleanly with 0 TypeScript or bundling errors (`Node v22.17.0`).

---

## 18. Known Limitations

1. **Single Admission per Student (MVP)**: Each `Student` record maps 1:1 to one `Admission` in MVP so `POST /students/{studentId}/payments` unambiguously targets a single admission. Returning students enrolling in another batch create a separate student/admission entry (mobile numbers are non-unique to support this).
2. **Maximum 999 Branches / 9,999,999 Receipts per Branch**: The 10-digit receipt format `BBBSSSSSSS` allocates 3 digits for branch code and 7 digits for sequential receipts per branch.
3. **No Authentication**: Login/RBAC is omitted per assignment scope (`Login is not required for this assignment`).
#   O n n o R o k o m _ _ p r o j e c t -  
 