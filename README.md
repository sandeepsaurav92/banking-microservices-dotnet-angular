# Banking Microservices — .NET Core + Angular

A portfolio / learning project that demonstrates an industry-style banking
platform: an Angular frontend talking to .NET 8 microservices through an API
gateway, with JWT authentication, role-based authorization, CQRS with
MediatR, Redis caching, Polly resilience, structured logging, correlation
IDs, rate limiting, Application Insights telemetry, and Azure Key Vault for
secrets. It is a learning project, not a real bank — no real money moves.

## Architecture

```mermaid
flowchart LR
    UI[Angular Web App] --> GW[API Gateway - YARP<br/>JWT validation, rate limiting, CORS]
    GW --> ID[Identity.API<br/>register / login / JWT]
    GW --> AC[Account.API<br/>CQRS + MediatR + Redis]
    GW --> TX[Transaction.API<br/>CQRS + MediatR]
    TX -- "HttpClient + Polly<br/>retry / circuit breaker / timeout" --> AC
    ID -- welcome email+SMS --> NT[Notification.API<br/>MailKit SMTP + Twilio SMS]
    TX -- transaction alerts --> NT
    ID --> DB1[(SQL Server<br/>IdentityDb)]
    AC --> DB2[(SQL Server<br/>AccountDb)]
    TX --> DB3[(SQL Server<br/>TransactionDb)]
    AC --> RD[(Redis cache)]
    ID -. secrets .-> KV[Azure Key Vault<br/>Managed Identity]
    AC -. secrets .-> KV
    TX -. secrets .-> KV
    GW -. telemetry .-> AI[Application Insights]
```

Each service owns its own database (database-per-service). Services never
read each other's tables; the Transaction service calls the Account service
over HTTP.

## Services

| Service | Responsibility | Key patterns |
|---|---|---|
| `src/ApiGateway` | Single entry point, routing, JWT validation, rate limiting, CORS | YARP reverse proxy |
| `src/Services/Identity/Identity.API` | Register/login, BCrypt password hashing, JWT issuing, Customer/Admin roles | JWT bearer auth |
| `src/Services/Account/Account.API` | Bank accounts, balances | CQRS + MediatR, FluentValidation pipeline, Redis cache-aside with invalidation on writes |
| `src/Services/Transaction/Transaction.API` | Deposit / withdraw / transfer, ledger history | CQRS + MediatR, balance checks, Polly-resilient calls to Account service |
| `src/Services/Notification/Notification.API` | Email + SMS alerts (welcome, deposit/withdraw/transfer, low-balance) | `IEmailSender` (MailKit SMTP), `ISmsSender` (Twilio REST), HTML templates, log-only fallback |
| `src/BuildingBlocks` | Shared cross-cutting code | ApiResponse envelope, global exception middleware, correlation ID middleware, Serilog, JWT + Key Vault + telemetry extensions |
| `src/Web/banking-web` | Angular frontend | Standalone components, JWT interceptor, auth guard, typed services |

## Tech stack

- **Backend:** .NET 8 / ASP.NET Core Web API, EF Core + SQL Server, MediatR
  (CQRS), FluentValidation, StackExchange.Redis, YARP, Polly, Serilog,
  Swashbuckle (Swagger with JWT support), BCrypt.Net
- **Frontend:** Angular 19 (standalone components), TypeScript, RxJS
- **Infra:** Docker + docker-compose locally; Azure Container Apps / App
  Service, Azure SQL, Azure Cache for Redis, Azure Key Vault, Application
  Insights in the cloud
- **CI:** GitHub Actions builds every backend project and the Angular app

## Run locally

```bash
cp .env.example .env        # local-dev placeholder secrets only
docker compose up --build   # gateway on http://localhost:5000
```

Then run the frontend:

```bash
cd src/Web/banking-web
npm install
npm start                   # http://localhost:4200
```

Try the flow: register → login → open an account → deposit → transfer.
Swagger for each service is at `/swagger` on its own port when run directly
(Identity 5001, Account 5002, Transaction 5003 by convention in appsettings).

> First start note: services use `EnsureCreated()` instead of EF migrations
> for portfolio simplicity. A production system would use migrations.

## Auth flow

1. `POST /api/auth/register` or `/api/auth/login` on the Identity service
   (through the gateway). Passwords are stored only as BCrypt hashes.
2. Identity returns a signed JWT containing user id, email and role
   (`Customer` or `Admin`) claims.
3. The Angular JWT interceptor attaches `Authorization: Bearer <token>` to
   every call; the auth guard blocks protected pages without a token.
4. The gateway validates the JWT before routing account/transaction traffic
   (defence in depth — each service validates it again).
5. Authorization: customers only ever see their own accounts/transactions;
   `Admin` role can see all. Ownership is checked in handlers, including on
   Redis cache hits.

## CQRS with MediatR

Commands (writes) and queries (reads) are separate request objects, each
with a single handler. Controllers stay thin: they translate HTTP into a
MediatR request. A `ValidationBehavior` pipeline runs FluentValidation
before every handler, so invalid input never reaches business logic. Reads
can be optimised independently of writes — e.g. `GetAccountById` uses Redis
cache-aside (check cache → miss → DB → cache with 2-minute TTL), and writes
invalidate the cached entry.

## Email & SMS notifications

A dedicated Notification service sends alerts on banking events:

- **Welcome** email + SMS when a user registers (phone number is captured at
  registration and carried in the JWT as a `phone_number` claim).
- **Transaction alerts** (email + SMS) on deposit, withdrawal and transfer,
  including a **low-balance alert** when the balance drops below 1000.

Design points:

- `IEmailSender` (MailKit SMTP) and `ISmsSender` (Twilio REST API) are
  abstractions — SendGrid / Azure Communication Services can replace them
  without touching callers. HTML email templates live in the service.
- SMTP and Twilio credentials come from configuration — **Azure Key Vault**
  in the cloud. When they are not configured (local dev), messages are
  **logged instead of sent**, so every flow works with zero setup.
- Senders call the Notification service fire-and-forget over HTTP with the
  internal API key; a notification failure never fails a registration or a
  money movement. Email and SMS are independent of each other.
- **Production upgrade:** publish events (`UserRegistered`,
  `MoneyTransferred`) to **Azure Service Bus** and let the Notification
  service consume them with retries/dead-lettering, instead of direct HTTP.

## Resilience (Polly)

The Transaction → Account HttpClient is wrapped with Polly policies:

- **Retry:** 3 attempts, exponential backoff with jitter, transient errors only
- **Circuit breaker:** opens after 5 consecutive failures for 30 seconds
- **Timeout:** 10 seconds, so a hung dependency fails fast

The gateway adds rate limiting (fixed window, 100 req/min per client) and
YARP downstream health handling at the edge. Correlation IDs
(`X-Correlation-ID`) are generated at the edge, forwarded between services,
echoed in responses, and attached to every log line.

## Telemetry & logging

- **Serilog** structured logs to console, enriched with correlation ID.
- **Application Insights** (`Microsoft.ApplicationInsights.AspNetCore`) is
  enabled only when `APPLICATIONINSIGHTS_CONNECTION_STRING` is set (from Key
  Vault / environment in Azure); locally it stays off and nothing breaks.
- Logs are structured and correlation-enriched, so the code is
  **OpenTelemetry-ready**: adding the OpenTelemetry exporter later needs no
  changes in service code.

## Azure deployment notes

- **Compute:** each service + gateway as a container on Azure Container Apps
  (or App Service for Containers), scaled independently.
- **Data:** Azure SQL Database per service; Azure Cache for Redis for the
  account cache.
- **Secrets:** connection strings, JWT signing key, internal API key and the
  Application Insights connection string live in **Azure Key Vault**. Apps
  read them via **Managed Identity** (`DefaultAzureCredential`) when
  `AZURE_KEY_VAULT_URI` is set — no secret is ever committed or baked into an
  image. Locally, `.env` placeholders are used instead.
- **Networking:** only the gateway is public; services stay on internal
  ingress / VNet. The internal API key is a second layer, not the only one.
- **Observability:** Application Insights + Log Analytics; health checks at
  `/health` on every service for Container Apps probes.

## More banking features

- **OTP for large transfers:** transfers above `Otp:Threshold` (default
  50,000) require a 6-digit one-time password sent by email + SMS
  (`POST /api/transactions/otp/send`). Only the SHA-256 hash is stored, with
  a 5-minute expiry and single use.
- **Daily transfer limit:** `Limits:DailyTransfer` (default 200,000/day per
  account) is enforced in the transfer handler.
- **Beneficiaries (payees):** add/list/remove saved payees
  (`/api/beneficiaries`) and transfer to them directly
  (`POST /api/transactions/transfer-to-beneficiary`).
- **Statement download:** `GET /api/transactions/account/{id}/statement`
  returns a CSV statement (date-range filters supported; PDF is roadmap).
- **Refresh tokens:** login/register also return a refresh token (hashed at
  rest, 7-day expiry). `POST /api/auth/refresh` rotates it;
  `POST /api/auth/logout` revokes it.
- **Audit log:** a MediatR pipeline behaviour in Account/Transaction writes
  an audit row for every command/query — who, what, when, success/failure,
  correlation id.
- **Admin dashboard:** Angular `/admin` area (Admin role only) with stats,
  all users, all accounts and recent transactions, backed by admin-only
  endpoints (`/api/admin/users`, `/api/admin/transactions`).
- **Tests:** xUnit unit tests in `tests/Banking.UnitTests` (validators,
  CQRS handlers with EF InMemory, JWT issuing, notification templates),
  run in CI.
- **Kubernetes:** manifests under `deploy/k8s` (deployments, services,
  configmap, secret placeholder, ingress, health probes).
- **Postman:** collection + local environment under `docs/postman`
  (`baseUrl`, `token` variables). Swagger UI per service supports JWT bearer.

## Screenshots

Premium deep-blue/red banking UI (split-screen auth, sidebar shell, gradient
balance card, quick actions). App pages (login, register, dashboard, account
detail, transfer, beneficiaries, admin) are in `docs/screenshots/`.
Screenshots use sample data with the backend mocked, not a live deployment.

## Honest limitations / roadmap

- Transfers are **not** a distributed transaction: debit, credit and ledger
  writes are separate calls, with a compensating refund if the credit leg
  fails. Production would add the **Outbox pattern + Saga** (or a message
  broker such as Azure Service Bus) for reliable cross-service consistency.
- EF `EnsureCreated()` instead of migrations; account numbers are
  demo-generated; statement is CSV only (no PDF yet).
- **Phase 2 roadmap (not built yet):** scheduled/recurring transfers, card
  service, loan/FD calculators, fraud alerts, SignalR real-time updates,
  multi-currency accounts, PDF statements, EF migrations, Service Bus events
  (`AccountCreated`, `MoneyTransferred`), OpenTelemetry exporter,
  integration tests with Testcontainers.

## Repository layout

```
src/
  ApiGateway/                  YARP gateway
  BuildingBlocks/              shared cross-cutting library
  Services/
    Identity/Identity.API/
    Account/Account.API/
    Transaction/Transaction.API/
    Notification/Notification.API/
  Web/banking-web/             Angular frontend
docker-compose.yml
.github/workflows/ci.yml
```

> **CI:** GitHub Actions (`.github/workflows/ci.yml`) builds every backend
> project, runs the xUnit tests, and builds the Angular frontend on each push.
