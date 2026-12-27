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

## Honest limitations / roadmap

- Transfers are **not** a distributed transaction: debit, credit and ledger
  writes are separate calls, with a compensating refund if the credit leg
  fails. Production would add the **Outbox pattern + Saga** (or a message
  broker such as Azure Service Bus) for reliable cross-service consistency.
- EF `EnsureCreated()` instead of migrations; no refresh tokens yet; account
  numbers are demo-generated; no unit/integration test project yet (CI
  currently verifies builds).
- Next steps: EF migrations, refresh tokens, Service Bus events
  (`AccountCreated`, `MoneyTransferred`), OpenTelemetry exporter, tests with
  Testcontainers, Kubernetes manifests.

## Repository layout

```
src/
  ApiGateway/                  YARP gateway
  BuildingBlocks/              shared cross-cutting library
  Services/
    Identity/Identity.API/
    Account/Account.API/
    Transaction/Transaction.API/
  Web/banking-web/             Angular frontend
docker-compose.yml
.github/workflows/ci.yml
```

> **CI note:** the GitHub Actions workflow is kept at `docs/ci-workflow.yml`
> because the token used to publish this repo lacks the `workflow` OAuth
> scope, so GitHub rejected pushing `.github/workflows/ci.yml`. Move it to
> `.github/workflows/ci.yml` (GitHub web UI works) to enable CI builds.
