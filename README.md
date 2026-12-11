# Policy Manager API

[![CI](https://github.com/Ivanpipi/policy-manager-api/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Ivanpipi/policy-manager-api/actions/workflows/ci.yml)

REST API for managing insurance policies and claims, built with ASP.NET Core 8 and SQL Server.

I worked for several years on insurance systems built with .NET Framework and ASP.NET MVC. This project is my way of
working through the same domain on the current stack: .NET 8, EF Core, JWT, Docker and automated tests.

## Stack

- .NET 8 / ASP.NET Core Web API
- Entity Framework Core 8 + SQL Server
- JWT authentication
- xUnit + EF Core InMemory for tests
- Docker / docker compose
- GitHub Actions (build + tests on every push)
- Swagger for exploring the API

## Domain

- **Customer**: policyholder, identified by a unique document number.
- **Policy**: belongs to a customer. Product (Auto, Home, Life), coverage period, premium and sum insured.
  Lifecycle: `Draft → Active → Cancelled`.
- **Claim**: filed against a policy. Lifecycle: `Open → Approved | Rejected`.

### Business rules

- A policy must end after it starts and cannot last longer than one year.
- Only draft policies can be activated, and only if the end date has not passed.
- Only active policies can be cancelled; the reason and date are stored.
- Claims can only be filed against active policies, with an incident date inside the coverage period and not in the future.
- The claimed amount cannot exceed the available coverage (sum insured minus open and approved claims). Rejected claims do not count.
- Claims can be approved or rejected only once.

Rule violations return `422` with a `ProblemDetails` body. Missing resources return `404` and concurrency conflicts return `409`.

## Running it

### With Docker

```bash
docker compose up --build
```

Swagger: http://localhost:8080/swagger

### Locally

Requires the .NET 8 SDK and a SQL Server instance (the `db` service from the compose file works).

```bash
docker compose up -d db
dotnet tool install --global dotnet-ef
dotnet ef database update -p src/PolicyManager.Api
dotnet run --project src/PolicyManager.Api
```

In the `Development` environment the API applies pending migrations and loads a few sample records on startup.

### Authentication

Every endpoint except the login requires a token. Request one with the demo user from `appsettings.json`:

```http
POST /api/auth/token
{ "username": "admin", "password": "admin123" }
```

Then send `Authorization: Bearer <token>` (in Swagger, use the **Authorize** button).

## Endpoints

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/token` | Get a JWT |
| GET | `/api/customers?term=&page=&pageSize=` | Search customers by name or document |
| GET | `/api/customers/{id}` | Get a customer |
| POST | `/api/customers` | Create a customer |
| GET | `/api/policies?customerId=&status=&productType=&startFrom=&startTo=&page=&pageSize=` | Search policies (filtered and paginated) |
| GET | `/api/policies/{id}` | Get a policy |
| POST | `/api/policies` | Create a policy (Draft) |
| POST | `/api/policies/{id}/activate` | Activate a policy |
| POST | `/api/policies/{id}/cancel` | Cancel a policy |
| GET | `/api/policies/{id}/claims` | List claims of a policy |
| POST | `/api/policies/{id}/claims` | File a claim |
| POST | `/api/claims/{id}/approve` | Approve a claim |
| POST | `/api/claims/{id}/reject` | Reject a claim |

## Design notes

- **Business rules live in the entities** (`Policy.Activate`, `Policy.Cancel`, `Claim.Approve`...). Services load data,
  call the domain and save; controllers only translate HTTP.
- **Read queries project straight to DTOs** with `Select` and `AsNoTracking`, so only the needed columns are loaded and
  the available coverage is calculated in SQL instead of loading every claim.
- **Indexes** on the columns used by the policy search (`CustomerId + Status`, `StartDate`) and unique indexes on the
  policy number and the customer document.
- **Optimistic concurrency** on policies through a `rowversion` column: if two requests modify the same policy, the
  second one gets a `409`.
- **`TimeProvider`** is injected instead of using `DateTime.Now`, so date rules can be tested with a fixed date.
- **Policy numbers** use the generated Id (`POL-2025-000123`). That needs a second save after the insert, but it avoids
  generating the number from a `COUNT`, which breaks under concurrent inserts.

## Tests

```bash
dotnet test
```

Unit tests cover the policy and claim business rules using EF Core InMemory and a fixed clock.

## Known limitations / next steps

- Two claims filed at the same time against the same policy could together exceed the available coverage. Fixing it
  would mean locking the policy row or bumping its row version when a claim is added.
- Integration tests against a real SQL Server (Testcontainers + `WebApplicationFactory`).
- Real users and roles instead of the single demo user.
- Automatic expiration of policies with a background job.
