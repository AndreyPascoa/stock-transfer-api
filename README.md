# Stock Transfer API

REST API in C# and ASP.NET Core that manages stock transfers between the stores of a retail chain. It controls each request from approval to delivery, reserves the stock so it is never promised twice, and suggests which stores should send products to the ones below their minimum.

## Project Overview

In a chain of building material stores, one store often runs out of a product while another one, sometimes in the same city, has more than it needs. Moving the product between them is cheaper than buying it again, but it needs control: the store that sends has to keep its own minimum, the units cannot be sold while they are on the way, and two managers cannot promise the same units to different stores.

This API registers stores, products and stock, follows each transfer through its lifecycle and, from the current stock, suggests where each missing unit should come from.

## Objectives

- Follow each transfer from the request to the delivery, with its full history
- Reserve the stock when a transfer is approved, so the units cannot be used twice
- Give the units back when an approved transfer is cancelled
- Protect the stock from concurrent changes (optimistic concurrency)
- Suggest transfers to the stores below their minimum, preferring stores in the same city
- Return errors in a standard format (Problem Details)

## Transfer Lifecycle

```
Requested ──approve──▶ Approved ──ship──▶ InTransit ──receive──▶ Received
    │                     │
    └──reject──▶ Rejected └──cancel──▶ Cancelled
    └──cancel──▶ Cancelled
```

| Step | What happens to the stock |
|------|---------------------------|
| `Requested` | Checks that the origin has the units available. Nothing is reserved yet. |
| `Approved` | The units are reserved at the origin. They are still there, but no longer available. |
| `InTransit` | The units leave the origin. |
| `Received` | The units are added to the destination. |
| `Rejected` | Needs a reason. Nothing changes. |
| `Cancelled` | If the transfer was approved, the reservation is released. |

Every change is saved in the transfer's history with the time and an optional note. Invalid moves, like shipping a transfer that was not approved, return `409 Conflict`.

### Concurrency

`StockItem` and `TransferRequest` have a `Version` used by EF Core as a concurrency token. If two managers approve transfers from the same stock at the same time, only the first one is saved; the second one gets `409 Conflict` and has to try again with the updated stock.

## Replenishment Suggestions

`GET /api/replenishment/suggestions` looks at every product and finds the stores that are below their minimum:

1. **Shortage** = minimum − available − units already on the way to the store.
2. **Surplus** of a store = available − minimum − units already requested from it. A store never goes below its own minimum to help another one.
3. Stores with the largest shortage are served first.
4. For each store, the units come first from stores **in the same city**, then from the stores with the largest surplus.
5. What no store can cover is shown as `uncovered`, so the buyer knows what has to be purchased.

The planner (`ReplenishmentPlanner`) is a pure class with no database access, so its rules are covered by unit tests.

## Tech Stack

- C# 14 and .NET 10
- ASP.NET Core Web API
- Entity Framework Core 10
- SQL Server (Docker) and SQLite (default, local)
- OpenAPI and Scalar
- xUnit v3 and WebApplicationFactory
- Docker and Docker Compose
- GitHub Actions

## Project Structure

```
src/
  StockTransfer.Domain/          entities and business rules: Store, Product, StockItem, TransferRequest
  StockTransfer.Application/     use cases, DTOs and the ReplenishmentPlanner
  StockTransfer.Infrastructure/  EF Core DbContext, mappings and demo data
  StockTransfer.Api/             controllers, error handling and startup
tests/
  StockTransfer.UnitTests/         domain rules and replenishment planner
  StockTransfer.IntegrationTests/  full HTTP flows and concurrency
```

## Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/api/stores` | Register a store |
| GET | `/api/stores` | List stores |
| GET | `/api/stores/{storeId}/stock` | Stock of a store |
| PUT | `/api/stores/{storeId}/stock/{productId}` | Set the counted quantity and the minimum |
| POST | `/api/products` | Register a product |
| GET | `/api/products` | List products |
| POST | `/api/transfers` | Request a transfer |
| GET | `/api/transfers?status=Approved&storeId=1` | List transfers |
| GET | `/api/transfers/{id}` | Transfer and its history |
| POST | `/api/transfers/{id}/approve` | Approve and reserve the stock |
| POST | `/api/transfers/{id}/ship` | Ship |
| POST | `/api/transfers/{id}/receive` | Receive at the destination |
| POST | `/api/transfers/{id}/reject` | Reject with a reason |
| POST | `/api/transfers/{id}/cancel` | Cancel |
| GET | `/api/replenishment/suggestions?productId=1` | Replenishment suggestions |
| GET | `/health` | Health check |

Full documentation: `http://localhost:8080/scalar` (Docker) or `http://localhost:5080/scalar` (local).

### Example

The demo data has five stores (Sorocaba, Votorantim, Itu and São Paulo) and five products, some of them below the minimum.

```bash
# Which stores need stock, and where it should come from
curl localhost:8080/api/replenishment/suggestions

# Request a transfer of 20 bags of cement from Sorocaba Centro to Sorocaba Campolim
curl -X POST localhost:8080/api/transfers -H "Content-Type: application/json" \
  -d '{"productId": 1, "originStoreId": 1, "destinationStoreId": 2, "quantity": 20, "note": "Weekend promotion"}'

curl -X POST localhost:8080/api/transfers/1/approve
curl -X POST localhost:8080/api/transfers/1/ship
curl -X POST localhost:8080/api/transfers/1/receive

# History of the transfer
curl localhost:8080/api/transfers/1
```

## Running

With Docker (API + SQL Server):

```bash
docker compose up --build
```

The API runs on port 8080. To use another port: `API_PORT=8081 docker compose up --build`.

Without Docker (SQLite file):

```bash
dotnet run --project src/StockTransfer.Api
```

## Tests

```bash
dotnet test --solution StockTransfer.slnx
```

- `StockItemTests` and `TransferRequestTests`: reservation, lifecycle and invalid moves
- `ReplenishmentPlannerTests`: same-city priority, units on the way, minimum of the origin and uncovered units
- `TransferFlowTests`: full HTTP flow, error codes and suggestions
- `ConcurrencyTests`: two approvals over the same stock
