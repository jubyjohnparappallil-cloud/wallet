# Mini Wallet Backend System

A production-ready mini wallet backend system built with .NET 8, C#, Entity Framework Core, and SQLite. Supports wallet creation, credit/debit operations, wallet-to-wallet transfers, and transaction history with pagination.

Includes a web-based UI for interactive testing.

---

## Table of Contents

- [How to Run the Project Locally](#how-to-run-the-project-locally)
- [Database Setup](#database-setup)
- [API List](#api-list)
- [Sample API Requests and Responses](#sample-api-requests-and-responses)
- [How Duplicate Transactions Are Handled](#how-duplicate-transactions-are-handled)
- [How Concurrent Debit/Transfer Requests Are Handled](#how-concurrent-debittransfer-requests-are-handled)
- [How Negative Balance Is Prevented](#how-negative-balance-is-prevented)
- [Performance Optimizations](#performance-optimizations)
- [What Can Be Improved With More Time](#what-can-be-improved-with-more-time)
- [Scaling for Production](#scaling-for-production)
- [Assumptions](#assumptions)

---

## How to Run the Project Locally

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (download and install the SDK)
- No external database needed (SQLite is file-based, auto-created)
- No Docker required

### Steps

```bash
# 1. Clone the repository
git clone <repository-url>
cd wallet

# 2. Restore NuGet packages
dotnet restore src/MiniWallet/MiniWallet.csproj

# 3. Run the application
dotnet run --project src/MiniWallet/MiniWallet.csproj
```

### Access

| URL | Description |
|-----|-------------|
| http://localhost:5000 | Web UI (interactive frontend) |
| http://localhost:5000/swagger | Swagger API documentation |

### Note for First-Time .NET Users

If you just installed .NET SDK:
- Close and reopen your terminal so it picks up the new PATH.
- Or run this before `dotnet` commands:
```powershell
$env:Path = [System.Environment]::GetEnvironmentVariable("Path","Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path","User")
```

---

## Database Setup

- **Database**: SQLite (file-based)
- **ORM**: Entity Framework Core
- **Auto-migration**: The database is created and migrated automatically on application startup via `db.Database.Migrate()`.
- **DB file**: `wallet.db` (created in the project directory on first run)
- **Connection string**: Configured in `appsettings.json`

**No manual database setup is required.** Just run the application.

Alternatively, a raw SQL schema script is available at `scripts/schema.sql` for reference.

---

## API List

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/wallets` | Create a new wallet |
| POST | `/api/wallets/{id}/credit` | Credit amount to a wallet |
| POST | `/api/wallets/{id}/debit` | Debit amount from a wallet |
| POST | `/api/wallets/transfer` | Transfer between two wallets |
| GET | `/api/wallets/{id}/balance` | Get wallet balance |
| GET | `/api/wallets/{id}/transactions` | Get transaction history (with filters & pagination) |

---

## Sample API Requests and Responses

### 1. Create Wallet

**Request:**
```bash
POST /api/wallets
Content-Type: application/json

{
  "name": "Rahul Kumar",
  "email": "rahul@gmail.com",
  "mobileNumber": "+919988776655",
  "initialBalance": 5000
}
```

**Response (201 Created):**
```json
{
  "success": true,
  "message": "Wallet created successfully.",
  "data": {
    "id": "a1648112-ed34-4c32-a708-b17de1067b61",
    "name": "Rahul Kumar",
    "email": "rahul@gmail.com",
    "mobileNumber": "+919988776655",
    "balance": 5000,
    "createdAt": "2026-07-31T06:10:04.819Z"
  }
}
```

### 2. Credit Wallet

**Request:**
```bash
POST /api/wallets/{walletId}/credit
Content-Type: application/json

{
  "amount": 1500,
  "referenceId": "CR-100"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Credit successful.",
  "data": {
    "transactionId": "325a5d7e-0f48-4cfc-900a-54b5ef52b1f3",
    "walletId": "a1648112-ed34-4c32-a708-b17de1067b61",
    "type": "Credit",
    "amount": 1500,
    "balanceBefore": 5000,
    "balanceAfter": 6500,
    "referenceId": "CR-100",
    "status": "Success",
    "createdAt": "2026-07-31T08:58:24.744Z"
  }
}
```

### 3. Debit Wallet

**Request:**
```bash
POST /api/wallets/{walletId}/debit
Content-Type: application/json

{
  "amount": 800,
  "referenceId": "DB-100"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Debit successful.",
  "data": {
    "transactionId": "4700f230-538c-45cb-9350-850cb34f17a1",
    "walletId": "a1648112-ed34-4c32-a708-b17de1067b61",
    "type": "Debit",
    "amount": 800,
    "balanceBefore": 6500,
    "balanceAfter": 5700,
    "referenceId": "DB-100",
    "status": "Success",
    "createdAt": "2026-07-31T08:58:31.071Z"
  }
}
```

### 4. Wallet-to-Wallet Transfer

**Request:**
```bash
POST /api/wallets/transfer
Content-Type: application/json

{
  "fromWalletId": "a1648112-ed34-4c32-a708-b17de1067b61",
  "toWalletId": "831c72f9-a2fd-4810-b391-96d21ac3362b",
  "amount": 2000,
  "referenceId": "TRF-100"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Transfer successful.",
  "data": {
    "transactionId": "1b808f75-918e-463d-8caf-350dc0e8dc0f",
    "walletId": "a1648112-ed34-4c32-a708-b17de1067b61",
    "type": "TransferOut",
    "amount": 2000,
    "balanceBefore": 5700,
    "balanceAfter": 3700,
    "referenceId": "TRF-100",
    "status": "Success",
    "createdAt": "2026-07-31T08:59:26.902Z"
  }
}
```

### 5. Get Wallet Balance

**Request:**
```bash
GET /api/wallets/{walletId}/balance
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Balance retrieved.",
  "data": {
    "walletId": "a1648112-ed34-4c32-a708-b17de1067b61",
    "userName": "Rahul Kumar",
    "currentBalance": 3700,
    "lastUpdated": "2026-07-31T08:59:26.902Z"
  }
}
```

### 6. Transaction History

**Request:**
```bash
GET /api/wallets/{walletId}/transactions?type=Credit&fromDate=2026-01-01&toDate=2026-12-31&pageNumber=1&pageSize=10
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Transactions retrieved.",
  "data": {
    "data": [
      {
        "transactionId": "325a5d7e-0f48-4cfc-900a-54b5ef52b1f3",
        "walletId": "a1648112-ed34-4c32-a708-b17de1067b61",
        "type": "Credit",
        "amount": 1500,
        "balanceBefore": 5000,
        "balanceAfter": 6500,
        "referenceId": "CR-100",
        "status": "Success",
        "createdAt": "2026-07-31T08:58:24.744Z"
      }
    ],
    "pageNumber": 1,
    "pageSize": 10,
    "totalCount": 1,
    "totalPages": 1
  }
}
```

### Error Response Example

**Insufficient Balance:**
```json
{
  "success": false,
  "message": "Insufficient balance."
}
```

**Validation Error (amount = 0):**
```json
{
  "errors": {
    "Amount": ["Amount must be greater than 0."]
  }
}
```

---

## How Duplicate Transactions Are Handled

Every credit, debit, and transfer request requires a unique `referenceId`.

**Mechanism:**

1. Before processing any transaction, the system checks if a transaction with the same `referenceId` already exists in the database.
2. If found, it returns the existing transaction response (idempotent response) without modifying the balance.
3. If not found, it proceeds with the operation.
4. A **unique database index** on `Transactions.ReferenceId` provides a final safety net against race conditions.

**Result:**
- Network retries don't cause double charges.
- Clients can safely retry without side effects.
- The same operation is never executed twice.

---

## How Concurrent Debit/Transfer Requests Are Handled

**Optimistic Concurrency Control** is used:

1. Each wallet has a `Version` field (concurrency token).
2. When a wallet balance is updated, the `Version` is incremented.
3. On `SaveChanges()`, EF Core adds a `WHERE Version = @originalVersion` clause to the UPDATE statement.
4. If another thread has modified the wallet between read and write, a `DbUpdateConcurrencyException` is thrown.
5. The API returns HTTP 409 Conflict with message: "Concurrent modification detected. Please retry."

**For Transfers (Atomic Operations):**
- A database transaction (`BeginTransactionAsync`) wraps both the sender debit and receiver credit.
- If any part fails (including concurrency conflicts), the entire transaction is rolled back.
- No partial state is ever persisted.

**Flow:**
```
Request 1: Read wallet (Version=5) → Debit → Save (WHERE Version=5) → SUCCESS (Version=6)
Request 2: Read wallet (Version=5) → Debit → Save (WHERE Version=5) → FAILS (version mismatch)
```

---

## How Negative Balance Is Prevented

Multiple layers of protection:

1. **Application-level check**: Before debiting, the code checks `wallet.Balance < request.Amount` and rejects the request if insufficient funds.
2. **Optimistic concurrency**: Even if two concurrent requests both pass the balance check simultaneously, only one will succeed at `SaveChanges()` due to the version check. The second request gets a concurrency exception and must retry (at which point the balance check will fail).
3. **Atomic transfers**: Database transactions ensure the sender's balance cannot go below zero even under concurrent transfer operations.

---

## Performance Optimizations

1. **Database Indexes:**
   - Unique index on `Wallets.Email` and `Wallets.MobileNumber` — fast duplicate checks
   - Unique index on `Transactions.ReferenceId` — O(1) idempotency lookups
   - Composite index on `(WalletId, CreatedAt)` — fast paginated transaction history
   - Composite index on `(WalletId, Type)` — fast filtered queries

2. **AsNoTracking for read operations:**
   - Balance checks and transaction history use `AsNoTracking()` to skip EF Core change tracking overhead.

3. **Minimal database round-trips:**
   - Wallet lookup and update happen in a single DbContext scope.
   - `FindAsync` uses the primary key index directly.

4. **Server-side pagination:**
   - Uses `Skip/Take` to prevent loading all data into memory.
   - Page size capped at 100.

5. **Async/await throughout:**
   - All I/O operations are async, freeing threads during DB calls.

6. **Lightweight SQLite:**
   - File-based, no network overhead, ideal for single-instance deployments.

**Expected performance: < 50ms for most operations under normal local testing (well within the 150-200ms target).**

---

## What Can Be Improved With More Time

1. **Automatic retry with exponential backoff** for concurrency conflicts instead of returning error to client.
2. **Distributed locking** (Redis SETNX) for per-wallet write serialization in multi-instance deployments.
3. **Event sourcing** for full auditability and replay capability.
4. **Rate limiting** per wallet to prevent abuse.
5. **JWT authentication** so users can only access their own wallets.
6. **Health check endpoint** (`/health`) for load balancer monitoring.
7. **Redis caching** for frequently accessed wallet balances.
8. **Structured logging with correlation IDs** using Serilog for distributed tracing.
9. **Unit and integration tests** with xUnit + in-memory database.
10. **API versioning** for backward compatibility.
11. **Webhook notifications** for transaction events.

---

## Scaling for Production

### Database
- Migrate from SQLite to **PostgreSQL** or **SQL Server** for proper concurrency support (row-level locking, MVCC, better write throughput).
- Add **read replicas** for read-heavy operations (balance checks, transaction history).
- Use **connection pooling** (PgBouncer or HikariCP equivalent).
- **Partition** transactions table by date for faster queries on large datasets.

### Application
- **Horizontal scaling**: Deploy multiple instances behind a load balancer (nginx/ALB).
- **Distributed locks**: Use Redis `SETNX` for wallet-level locks to serialize writes per wallet across instances.
- **Message queue** (RabbitMQ/Kafka): Async processing of non-critical operations (notifications, audit logs, analytics).
- **CQRS pattern**: Separate read and write models for independent scaling.

### Infrastructure
- **Containerization**: Docker + Kubernetes for orchestration and auto-scaling.
- **API Gateway**: Rate limiting, authentication, request routing, circuit breaker.
- **Monitoring**: Prometheus + Grafana for metrics; ELK/Seq for centralized logging.
- **Auto-scaling**: Scale based on request latency (P99) and queue depth.

### Data
- **Archival**: Move old transactions to cold storage after retention period.
- **Backup**: Automated daily backups with point-in-time recovery.
- **Sharding**: Shard wallets by user ID for extreme scale.

---

## Assumptions

1. **Single-instance deployment** for this assignment (SQLite is suitable; optimistic concurrency handles most race conditions).
2. **UTC timestamps** are used throughout for consistency across time zones.
3. **Reference ID is client-generated** and must be unique per operation to enable idempotency.
4. **No authentication** is implemented — focus is on wallet logic and transaction safety.
5. **Initial balance** defaults to 0 if not provided during wallet creation.
6. **Transaction types**: `Credit`, `Debit`, `TransferIn` (receiver side), `TransferOut` (sender side).
7. **Decimal precision**: 2 decimal places for currency amounts.
8. **Transfer creates two linked transactions**: one debit on sender, one credit on receiver, linked via `RelatedTransactionId`.
9. **Page size is capped at 100** to prevent excessive data retrieval.
10. **Currency is assumed to be single** (no multi-currency support).

---

## Tech Stack

| Technology | Purpose |
|------------|---------|
| .NET 8 / ASP.NET Core | Web framework |
| C# | Programming language |
| Entity Framework Core | ORM |
| SQLite | Database |
| FluentValidation | Request validation |
| Swashbuckle | Swagger/OpenAPI documentation |

---

## Project Structure

```
wallet/
├── MiniWallet.sln                        # Solution file
├── README.md                             # This file
├── .gitignore                            # Git ignore rules
├── docs/
│   └── MiniWallet.postman_collection.json  # Postman collection
├── scripts/
│   └── schema.sql                        # Raw SQL schema (reference)
└── src/MiniWallet/
    ├── MiniWallet.csproj                 # Project file with dependencies
    ├── Program.cs                        # Application entry point & DI config
    ├── appsettings.json                  # Configuration
    ├── Controllers/
    │   └── WalletsController.cs          # REST API endpoints
    ├── Models/
    │   ├── Wallet.cs                     # Wallet entity
    │   └── Transaction.cs                # Transaction entity
    ├── Data/
    │   └── WalletDbContext.cs            # EF Core DbContext
    ├── DTOs/
    │   ├── Requests.cs                   # Request models
    │   └── Responses.cs                  # Response models
    ├── Services/
    │   ├── IWalletService.cs             # Service interface
    │   └── WalletService.cs              # Business logic
    ├── Validators/
    │   └── CreateWalletValidator.cs      # FluentValidation rules
    ├── Middleware/
    │   ├── ExceptionHandlingMiddleware.cs  # Global error handler
    │   └── RequestLoggingMiddleware.cs     # Request/response logging
    ├── Migrations/                       # EF Core migrations
    ├── Properties/
    │   └── launchSettings.json           # Dev server config
    └── wwwroot/
        └── index.html                    # Frontend UI
```

---

## Postman Collection

A Postman collection is included at `docs/MiniWallet.postman_collection.json`. Import it into Postman to test all endpoints with pre-configured requests.
