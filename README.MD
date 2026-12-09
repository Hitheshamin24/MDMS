/usage# MDMS – Meter Data Management System

MDMS is a .NET 10 Clean Architecture application for managing electricity zones, customers, smart meters, readings, bulk meter commands, billing, mock payments, high-consumption alerts, and reporting.

---

## Solution Structure

- **Backend**
  - `Backend/MDMS.Domain` — Domain entities, enums, and common base classes (`BulkCommandRequest`, `MeterCommand`, `Bill`, `BillDay`, `Payment`, `Alert`, `Meter`, `MeterReading`, `Zone`, `ZoneSettings`, `User`, etc.).
  - `Backend/MDMS.Application` — DTOs, service interfaces, repository interfaces, and business logic (`BulkMeterCommandService`, `MeterCommandProcessor`, `BillService`, `PaymentService`, `AlertService`, etc.).
  - `Backend/MDMS.Infrastructure` — EF Core `ApplicationDbContext` (PostgreSQL), migrations, repositories, ASP.NET Core Identity + JWT authentication, and RabbitMQ publisher/simulator.
  - `Backend/MDMS.API` — ASP.NET Core Web API with JWT authentication, role/zone authorization policies, and Swagger UI.
  - `Backend/MDMS.Worker` — .NET Background Worker Service consuming RabbitMQ meter commands (`mdms.meter.commands`), simulating command execution, recording automated readings, and updating PostgreSQL statuses.
  - `Backend/MDMS.Tests` — xUnit automated unit and workflow tests.
- **Frontend**
  - `Frontend/MDMS.Web` — ASP.NET Core MVC + Razor Views web portal communicating exclusively with `MDMS.API` via `IMdmsApiClient` using HttpOnly cookie + JWT refresh sessions.

---

## Prerequisites (Windows Local Setup)

1. **.NET 10 SDK**
2. **PostgreSQL** (running locally)
3. **RabbitMQ** (installed natively on Windows with AMQP on port `5672` and Management UI on port `15672`)

---

## Configuration

Never commit connection strings or JWT signing keys to Git. Configure sensitive values using **.NET User Secrets** (in `Development`) or **Environment Variables**.

### 1. Database Connection & JWT Signing Key

`MDMS.API` and `MDMS.Worker` share `UserSecretsId`: `f5e8c4b9-13b3-4d8b-85f3-09df1f73f932`.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mdms;Username=postgres;Password=YOUR_PASSWORD" --project Backend/MDMS.API/MDMS.API.csproj
dotnet user-secrets set "Jwt:SigningKey" "<BASE64_32_BYTE_KEY>" --project Backend/MDMS.API/MDMS.API.csproj
```

### 2. Phase 3 Application Settings (`appsettings.json`)

Default non-secret settings in `Backend/MDMS.API/appsettings.json` and `Backend/MDMS.Worker/appsettings.json`:

- **RabbitMQ**:
  - `RabbitMQ:HostName` (`localhost`)
  - `RabbitMQ:Port` (`5672` — AMQP port; `15672` is the Management web UI)
  - `RabbitMQ:VirtualHost` (`/`)
  - `RabbitMQ:CommandQueueName` (`mdms.meter.commands`)
  - `RabbitMQ:MaxRetries` (`3`)
  - Optional credentials via environment variables / User Secrets: `RabbitMQ:UserName`, `RabbitMQ:Password` (default `guest`/`guest` for local dev)
- **Fixed-Tariff Billing**:
  - `Billing:FixedTariffPerKwh` (`6.5`)
  - `Billing:DueDaysAfterBillingMonth` (`14`)
- **High Consumption Alerts**:
  - `Alerts:DefaultHighConsumptionThreshold` (`300.0`, fallback when a zone has no `ZoneSettings.HighConsumptionThreshold`)
- **Frontend API Base URL** (`Frontend/MDMS.Web/appsettings.json`):
  - `ApiSettings:BaseUrl` (`http://localhost:5054/`)

---

## Database Migrations

Existing migrations in `Backend/MDMS.Infrastructure/Persistence/Migrations`:

1. `InitialCreate`
2. `AddRefreshTokens`
3. `AddBulkCommandEntities`
4. `AddPayments`

Apply pending migrations without dropping or resetting existing Phase 1/2 data:

```powershell
dotnet tool run dotnet-ef database update --project Backend/MDMS.Infrastructure --startup-project Backend/MDMS.API
```

---

## Running the Applications

Open three terminals from the repository root (`D:\Training\.NET\Project\MDMS`):

1. **Backend API (`http://localhost:5054`, Swagger at `http://localhost:5054/swagger`)**:
   ```powershell
   dotnet run --project Backend/MDMS.API/MDMS.API.csproj
   ```
2. **Background Worker Service (RabbitMQ consumer)**:
   ```powershell
   dotnet run --project Backend/MDMS.Worker/MDMS.Worker.csproj
   ```
3. **Frontend Web App (`http://localhost:5137`)**:
   ```powershell
   dotnet run --project Frontend/MDMS.Web/MDMS.Web.csproj
   ```

### Seeded Accounts & Initial Password Setup

On startup, `DatabaseSeeder` and `IdentityAccountSeeder` ensure sample zones, meters, readings, bills, alerts, and Identity accounts exist (created without passwords for security):
- `enterpriseadmin@mdms.com` (`EnterpriseAdmin`)
- `admin1@mdms.com` .. `admin4@mdms.com` (`ZoneAdmin`)
- `customer1_1@mdms.com` etc. (`Customer`)

Use the password setup flow (`/Auth/RequestPasswordSetup` in `MDMS.Web` or `POST /api/Auth/request-password-setup` + `POST /api/Auth/set-password`) if a seeded user does not have a password set yet.

---

## Phase 3 API Endpoints

### Bulk Meter Commands (`EnterpriseAdmin` & `ZoneAdmin`, zone-restricted)
- `POST /api/meter-commands/bulk` — Validates meter IDs, rejects empty/duplicate selections, persists `BulkCommandRequest` + `MeterCommand` (`Pending`), publishes to RabbitMQ (`Queued`). Supports `PingMeter (1)` and `RequestLatestReading (2)`.
- `GET /api/meter-commands` — Lists recent bulk command requests in the caller's authorized scope.
- `GET /api/meter-commands/{requestId}` — Request-level status summary (`PendingCount`, `QueuedCount`, `ProcessingCount`, `SucceededCount`, `FailedCount`, `OverallStatus`).
- `GET /api/meter-commands/{requestId}/commands` — Individual meter command statuses, retry counts, and results.

### Fixed-Tariff Billing (`AdminAccess` for generation; all authenticated roles for reads)
- `POST /api/billing/generate` — Generates bills for `{ year, month, zoneId?, meterId? }` from `MeterReadings` at `Billing:FixedTariffPerKwh`, preventing duplicate bills for the same `(MeterId, BillingMonth)`.
- `GET /api/Bills` (plus `paged`, `{id}`, `customer/{customerId}`, `meter/{meterId}`, `status/{status}`) — Existing Phase 1 billing endpoints preserved.

### Mock Payments (`Customer` only for paying own bills)
- `POST /api/bills/{id}/payments/mock` — Simulates `UPI`, `Card`, `NetBanking`, or `Wallet` payments (`simulateSuccess: true | false`), stores `PaymentReference`, `Amount`, `Method`, `Status`, `PaidAt`, updates `Bill.Status`, and rejects duplicate payments on already paid bills (`409 Conflict`).
- `GET /api/bills/{id}/payments` — Lists payment attempts for a bill (authorized by role/zone/ownership).

### High Consumption Alerts
- `GET /api/Alerts` (plus `paged`, `{id}`, `zone/{zoneId}`, `customer/{customerId}`, `status/{status}`, `severity/{severity}`) — Retrieves alerts filtered by role and zone.
- `POST /api/alerts/evaluate` — Admin-only threshold evaluation for a meter's consumption, preventing duplicate open/same-period alerts. (Also triggered automatically during bill generation and `RequestLatestReading`.)

---

## Automated Testing

Run all unit and workflow tests:

```powershell
dotnet test Backend/MDMS.Tests/MDMS.Tests.csproj
```

---

## Manual Verification Checklist

1. **Authorization & Zone Isolation**:
   - Login as `Customer` → verify `Bulk Commands` is hidden in `MDMS.Web`, `POST /api/meter-commands/bulk` returns `403`, and paying another customer's bill returns `403`.
   - Login as `ZoneAdmin` (`admin1@mdms.com`) → verify targeting Zone 2 meters in bulk commands, billing generation, or alert evaluation returns `403`.
2. **Bulk Commands & Worker Flow**:
   - In `MDMS.Web` → **Bulk Commands**, select active meters and send `Ping Meter` and `Request Latest Reading`.
   - Observe `MDMS.Worker` logs and verify request status transitions from `Queued` → `Completed` and `MeterReadings` gains a new `Automated` reading.
3. **Billing & Duplicate Protection**:
   - In **Bills** (as Admin), generate bills for a valid month/year without existing bills → verify `Bill` amount equals `consumption * 6.5`. Re-run for the same period → verify duplicate bill prevention (`409 Conflict`).
4. **Mock Payments**:
   - In **Bills** (as Customer), click **Pay Now** → test **Simulate Payment Failure** (bill remains unpaid, failure recorded in **Payments**) → test **Simulate Payment Success** (bill becomes `Paid`, payment reference recorded) → retry payment via API to verify duplicate protection (`409 Conflict`).
5. **High Consumption Alerts**:
   - In **Alerts** (as Admin), evaluate consumption above the zone threshold (`300`) → verify a `HighConsumption` alert appears once and re-evaluating the same meter does not create duplicates.
