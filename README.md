# Stock Transfer

Full-stack application that manages stock transfers between the stores of a retail chain. The back-end is a REST API in C# and ASP.NET Core; the front-end is a web app in Next.js, React and TypeScript. It controls each request from approval to delivery, reserves the stock so it is never promised twice, and suggests which stores should send products to the ones below their minimum.

![Replenishment screen](docs/replenishment.png)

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
- Next.js 16, React 19 and TypeScript
- Playwright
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
web/                               Next.js web app
```

## Web App

The web app (`web/`) is used by the store managers, so its screens are in Portuguese. It has four screens:

| Screen | Path | What it does |
|--------|------|--------------|
| Reposição | `/` | What needs action now: stores below the minimum, transfers waiting for approval, units on the way and units to buy. Each suggestion opens the request form already filled in. |
| Transferências | `/transferencias` | Transfers filtered by status, with the history and only the actions that are valid for the current status. |
| Nova transferência | `/transferencias/nova` | Request form in three steps, with the stores that can send the product. |
| Estoque por loja | `/estoque` | Stock, reserved and available units of each store, with inline count adjustment. |

| Transfers | New transfer |
|-----------|--------------|
| ![Transfers screen](docs/transfers.png) | ![New transfer screen](docs/new-transfer.png) |

### UX decisions

- **Most urgent first.** The first screen opens on what needs action, and suggestions come from the largest shortage to the smallest.
- **Prevent the error instead of reporting it.** The form shows how much each store can send. Stores that cannot send are disabled, more than the store has is blocked while typing, and going below the origin's own minimum is allowed but shown as a warning before the request.
- **One primary action at a time.** The transfer detail only offers the moves the API accepts for that status. Rejecting asks for a reason, and approving shows how much will be left at the origin.
- **Status never depends on colour alone.** Every status has colour, a dot and a label.
- **State in the URL.** Filters, the selected transfer and the selected store are in the URL, so a link or a reload opens the same view.
- **Accessible.** Real buttons, links and labelled fields, keyboard focus, 44 px touch targets, contrast of at least 4.5:1 and a layout that works on a phone.

### Web stack and structure

Next.js 16 (App Router), React 19, TypeScript, Tailwind CSS 4 and Playwright. The browser never calls the API directly: `src/app/api/[...path]/route.ts` forwards only the routes the screens use to `API_BASE_URL`.

```
web/src/
  app/          pages, the API proxy and the health route
  components/   app shell, icons, feedback and status badge
  features/     replenishment, transfers and stock: components and screen rules
  lib/          API client, useResource hook, types and formatting
web/tests/
  e2e/          Playwright tests on desktop and mobile, with the API mocked
  support/      echo server used to test the proxy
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
| GET | `/api/products/{productId}/stock` | Stock of a product in every store and how much each one can send |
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

With Docker (web app + API + SQL Server):

```bash
docker compose up --build
```

- Web app: `http://localhost:3000`
- API: `http://localhost:8080` (documentation at `/scalar`)

To use other ports: `WEB_PORT=3001 API_PORT=8081 docker compose up --build`.

Without Docker (API with a SQLite file, web app in development mode):

```bash
dotnet run --project src/StockTransfer.Api
cd web && npm install && npm run dev
```

## Tests

```bash
dotnet test --solution StockTransfer.slnx
```

- `StockItemTests` and `TransferRequestTests`: reservation, lifecycle and invalid moves
- `ReplenishmentPlannerTests`: same-city priority, units on the way, minimum of the origin and uncovered units
- `TransferFlowTests`: full HTTP flow, error codes, suggestions and stock per product
- `ConcurrencyTests`: two approvals over the same stock

```bash
cd web
npm run lint && npm run typecheck && npm run build
npx playwright install chromium
npm run test:e2e
```

- `replenishment.spec.ts`: summary, search, store filter, pre-filled request and retry after an error
- `new-transfer.spec.ts`: suggested origin, validation while typing, request body and API refusal
- `transfers.spec.ts`: status filter in the URL, actions per status, approval, rejection reason and conflicts
- `stock.spec.ts`: status per product, count adjustment and empty state
- `proxy.spec.ts`: allowed routes, blocked routes and error status passed through
