# MyKids API

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)
[![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)](https://docs.docker.com/compose/)
[![License](https://img.shields.io/badge/license-private-lightgrey)](https://github.com/a-3562/MyKids)

**Repository:** https://github.com/a-3562/MyKids

Backend API for a kids’ e-commerce shop: catalog & inventory, concurrent-safe orders, payments, and admin reporting. Built so a trainer can clone the repo, run one command, and exercise the full flow from Swagger or Postman.

---

## Table of contents

- [MyKids API](#mykids-api)
  - [Table of contents](#table-of-contents)
  - [Features](#features)
  - [Tech stack](#tech-stack)
  - [Quick start](#quick-start)
    - [Local run (optional)](#local-run-optional)
  - [Architecture](#architecture)
    - [Request pipeline (order matters)](#request-pipeline-order-matters)
    - [Layering rules](#layering-rules)
  - [Database \& ERD](#database--erd)
    - [ERD (entity-relationship diagram)](#erd-entity-relationship-diagram)
    - [Tables (what each is for)](#tables-what-each-is-for)
    - [Important constraints](#important-constraints)
  - [Domain flows](#domain-flows)
    - [Order status](#order-status)
    - [Create order (last-item safe)](#create-order-last-item-safe)
    - [Pay (atomic + idempotent)](#pay-atomic--idempotent)
    - [Cancel](#cancel)
  - [API design](#api-design)
    - [Conventions](#conventions)
    - [Endpoint map](#endpoint-map)
    - [Auth in Swagger](#auth-in-swagger)
  - [Security \& HTTP hardening](#security--http-hardening)
  - [Configuration](#configuration)
  - [Seeded demo data](#seeded-demo-data)
  - [Postman](#postman)
  - [Demos (concurrency \& payments)](#demos-concurrency--payments)
    - [Last-item race](#last-item-race)
    - [Payment retry](#payment-retry)
  - [Project layout](#project-layout)
  - [Troubleshooting](#troubleshooting)
  - [License](#license)

---

## Features

| Area | What it does |
|------|----------------|
| **Auth** | Register / login with **BCrypt** password hashes and **JWT** access tokens. Roles: `Admin`, `Customer`. |
| **Products** | Public list/search/filter/sort/pagination. Admin create, **PATCH** partial update, soft delete, stock adjust + inventory history. |
| **Orders** | Customer places orders; stock reserved immediately; status `Pending`. Optimistic concurrency so two buyers of the last item cannot both succeed. |
| **Cancel** | Customer (own) or admin (any) cancels a `Pending` order and **restores stock** with an inventory adjustment. |
| **Payments** | `POST /payments` with `{ orderId }` records payment for the order total and marks the order `Paid` in **one transaction**. Retry returns the same payment (**200**). |
| **Admin** | `GET /admin/orders` lists every order with optional `status` / `customerId` filters. |
| **Health** | `/health/live` (process) and `/health/ready` (SQL Server), excluded from rate limiting. |
| **Docs** | Swagger UI always on, JWT **Authorize**, XML summaries, request examples, response codes. |
| **Ops** | Docker multi-stage image (non-root), Compose (SQL + API), migrate + seed on startup. |

---

## Tech stack

| Layer | Choice |
|-------|--------|
| Runtime | .NET **10** / ASP.NET Core |
| API style | Controllers + feature folders |
| ORM | EF Core **10** + Fluent API (no data annotations on entities) |
| Database | **SQL Server 2022** (Docker) |
| Auth | JWT Bearer + **BCrypt.Net-Next** |
| Validation | **FluentValidation** |
| Errors | RFC 9457 **ProblemDetails** + global exception handler |
| Docs | `Microsoft.AspNetCore.OpenApi` + Swagger UI |
| Config | Environment variables / `.env` via **DotNetEnv** |
| Containers | Multi-stage `Dockerfile` + `docker-compose.yml` |

---

## Quick start

Needs [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Compose v2). On Apple Silicon, enable **Rosetta for x86/64** so SQL Server can run.

```bash
git clone https://github.com/a-3562/MyKids.git
cd MyKids
chmod +x start.sh
./start.sh
```

`start.sh` creates `.env` from `.env.example` if missing, clears leftover MyKids containers, then runs `docker compose up --build`.

When the `api` service is healthy:

| Resource | URL |
|----------|-----|
| Swagger UI | http://localhost:8080/swagger |
| OpenAPI JSON | http://localhost:8080/openapi/v1.json |
| Live | http://localhost:8080/health/live |
| Ready | http://localhost:8080/health/ready |

**Manual equivalent**

```bash
cp .env.example .env
docker compose down --remove-orphans
docker compose up --build
```

Use **`docker compose up --build`**, not `docker compose run`.

### Local run (optional)

```bash
docker compose up -d sqlserver
cp .env.example .env   # if needed
dotnet run --project src/MyKids.Api --launch-profile http
```

API: http://localhost:5114/swagger

---

## Architecture

Single deployable project (`src/MyKids.Api`) organised by **features**, with shared domain and infrastructure.

```text
                    ┌─────────────────────────────────────────┐
                    │              Client / Swagger            │
                    └────────────────────┬────────────────────┘
                                         │ HTTP JSON
                    ┌────────────────────▼────────────────────┐
                    │  Middleware: compression → rate limit   │
                    │  → authN/authZ → controllers            │
                    └────────────────────┬────────────────────┘
                                         │
          ┌──────────────────────────────┼──────────────────────────────┐
          ▼                              ▼                              ▼
   Features/Auth              Features/Products                  Features/Orders
   Features/Payments          (services + validators + DTOs)     Features/Admin
          │                              │                              │
          └──────────────────────────────┼──────────────────────────────┘
                                         ▼
                              Domain (entities, enums, rules)
                                         ▼
                     Infrastructure (EF Core, JWT, health, OpenAPI)
                                         ▼
                                   SQL Server
```

### Request pipeline (order matters)

1. **Exception handler** → ProblemDetails for expected and unexpected errors  
2. **Response compression** (gzip)  
3. **Rate limiter** (global + stricter auth policy)  
4. **OpenAPI / Swagger**  
5. **Authentication / Authorization**  
6. **Health endpoints** (anonymous, rate-limit exempt)  
7. **Controllers** + FluentValidation filter  

### Layering rules

- **Controllers** stay thin: auth attributes, status codes, call services.  
- **Services** own use cases and transactions (`SaveChanges` / `RetryOnConflictAsync`).  
- **Domain entities** enforce business rules (order state, stock, prices).  
- **Fluent configurations** own the schema (keys, indexes, checks, concurrency tokens).

---

## Database & ERD

EF Core applies migrations on startup (`Database__MigrateOnStartup`). Schema is defined with Fluent API under `Infrastructure/Data/Configurations`.

### ERD (entity-relationship diagram)




```mermaid
erDiagram
    USERS ||--o{ ORDERS : places
    ORDERS ||--|{ ORDER_ITEMS : contains
    PRODUCTS ||--o{ ORDER_ITEMS : "ordered as"
    PRODUCTS ||--o{ INVENTORY_ADJUSTMENTS : "has history"
    ORDERS ||--o{ INVENTORY_ADJUSTMENTS : causes
    ORDERS ||--o| PAYMENTS : "paid by"

    USERS {
        uniqueidentifier Id PK
        nvarchar Email UK
        nvarchar PasswordHash "BCrypt"
        nvarchar FullName
        nvarchar Role "Admin | Customer"
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    PRODUCTS {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Description
        nvarchar Category
        decimal Price "CHECK > 0"
        int Stock "CHECK >= 0"
        bit IsActive "soft delete"
        uniqueidentifier Version "concurrency token"
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ORDERS {
        uniqueidentifier Id PK
        uniqueidentifier CustomerId FK
        nvarchar Status "Pending|Paid|Cancelled|Failed"
        decimal TotalAmount
        uniqueidentifier Version "concurrency token"
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    ORDER_ITEMS {
        uniqueidentifier Id PK
        uniqueidentifier OrderId FK
        uniqueidentifier ProductId FK
        nvarchar ProductName "snapshot"
        decimal UnitPrice "snapshot from DB"
        int Quantity "CHECK > 0"
        decimal LineTotal
    }
    INVENTORY_ADJUSTMENTS {
        uniqueidentifier Id PK
        uniqueidentifier ProductId FK
        int QuantityChange "+ / -"
        int StockAfter
        nvarchar Reason "InitialStock|Restock|Manual|OrderPlaced|OrderCancelled"
        uniqueidentifier OrderId FK "nullable"
        uniqueidentifier PerformedBy "nullable"
        datetime2 CreatedAt
    }
    PAYMENTS {
        uniqueidentifier Id PK
        uniqueidentifier OrderId FK "UNIQUE"
        decimal Amount
        nvarchar Status "Succeeded"
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
```

### Tables (what each is for)

| Table | Purpose |
|-------|---------|
| **Users** | Accounts. Unique email. Role `Admin` or `Customer`. Password stored as BCrypt hash only. |
| **Products** | Catalog. Soft-deleted via `IsActive = false`. `Stock >= 0`, `Price > 0` (check constraints). `Version` is an optimistic concurrency token. |
| **Orders** | Header: customer, status, total. `Version` concurrency token so pay/cancel/create races stay consistent. |
| **OrderItems** | Lines with **price snapshot** (`ProductName`, `UnitPrice`) so later catalog changes do not rewrite history. |
| **Payments** | At most **one** payment per order (`UNIQUE(OrderId)`). Amount copied from `Orders.TotalAmount`. |
| **InventoryAdjustments** | Append-only stock ledger (`InitialStock`, `Restock`, `Manual`, `OrderPlaced`, `OrderCancelled`). |

### Important constraints

- `Users.Email` — unique index  
- `Payments.OrderId` — unique (idempotent pay / no double charge row)  
- `Products.Version` / `Orders.Version` — concurrency tokens  
- Check constraints on stock, price, amounts, quantities  
- FKs use `Restrict` where history must not disappear when a related row is soft-deleted  

`CreatedAt` / `UpdatedAt` are filled by an **audit interceptor** on save.

---

## Domain flows

### Order status

```mermaid
stateDiagram-v2
    [*] --> Pending: create order (stock reserved)
    Pending --> Paid: POST /payments
    Pending --> Cancelled: POST /orders/{id}/cancel (stock restored)
    Pending --> Failed: (reserved for decline-style flows)
    Paid --> [*]
    Cancelled --> [*]
    Failed --> [*]
```

Only **Pending** orders can be paid or cancelled. Other transitions return **409**.

### Create order (last-item safe)

1. Load active products for the requested ids.  
2. Domain adds lines using **DB prices** (client prices ignored).  
3. Decrease stock + write `OrderPlaced` adjustments.  
4. Insert `Order` as `Pending`.  
5. Single `SaveChanges`. On concurrency conflict, **retry** with fresh data; still no stock → **409**.

### Pay (atomic + idempotent)

1. Load order owned by the caller.  
2. Already `Paid` → return existing payment (**200**).  
3. Else `Payment.For(order)` marks `Paid` and creates `Succeeded` payment.  
4. One `SaveChanges`. Unique `OrderId` / version conflict → reload and return the winner’s payment.

### Cancel

1. Load owned order (admin may cancel any).  
2. `order.Cancel()` only if `Pending`.  
3. Restore stock + `OrderCancelled` adjustments in the same save.

---

## API design

Full endpoint notes: [API.md](API.md). Interactive: `/swagger`.

### Conventions

- JSON, camelCase  
- Enums as strings  
- Validation errors → **400** `ValidationProblemDetails`  
- Business conflicts → **409** ProblemDetails  
- Missing or non-owned resources → **404** (no ID probing across customers)  
- Pagination: `page`, `pageSize` (max 100)  

### Endpoint map

| Method | Path | Role | Summary |
|--------|------|------|---------|
| POST | `/auth/register` | Public | Create customer (no token; login next) |
| POST | `/auth/login` | Public | JWT |
| GET | `/auth/me` | Bearer | Current user |
| GET | `/products` | Public | Search / filter / sort / page |
| GET | `/products/{id}` | Public | One active product |
| POST | `/products` | Admin | Create |
| PATCH | `/products/{id}` | Admin | Partial update |
| DELETE | `/products/{id}` | Admin | Soft delete |
| POST | `/products/{id}/stock` | Admin | Adjust stock |
| GET | `/products/{id}/inventory-history` | Admin | Stock ledger |
| POST | `/orders` | Customer | Place order |
| GET | `/orders` | Customer | Own orders |
| GET | `/orders/{id}` | Customer/Admin | Details |
| POST | `/orders/{id}/cancel` | Customer/Admin | Cancel + restore stock |
| GET | `/admin/orders` | Admin | All orders |
| POST | `/payments` | Customer | Record payment |
| GET | `/payments/{id}` | Customer/Admin | Payment details |
| GET | `/health/live` | Public | Liveness |
| GET | `/health/ready` | Public | Readiness (DB) |

### Auth in Swagger

1. `POST /auth/login` with a seeded account  
2. Copy `accessToken`  
3. Click **Authorize** → paste token **without** the word `Bearer`

---

## Security & HTTP hardening

| Control | Behaviour |
|---------|-----------|
| **Passwords** | BCrypt hashes; never stored or logged in plain text. Login uses a dummy hash path so timing does not reveal whether an email exists. |
| **JWT** | HMAC-SHA256. `Jwt__Key` must be ≥ 32 bytes; validated at startup. Issuer / audience / lifetime from config. |
| **Roles** | `[Authorize(Roles = ...)]` on admin and customer-only actions. |
| **Ownership** | Customers only see their orders/payments; others look like **404**. |
| **Rate limiting** | **API:** **5** req/min per IP. **Auth** (`/auth/login`, `/auth/register`): **5** req/min per IP → **429**. **Excluded:** `/swagger`, `/openapi`, `/health`. |
| **Compression** | **Gzip** response compression (including `application/problem+json`). |
| **Validation** | FluentValidation on every request body / query DTO. |
| **Errors** | Global handler maps domain errors to ProblemDetails; unexpected errors return a generic 500 (no stack traces to clients). |
| **Secrets** | `.env` git-ignored; only `.env.example` is committed. Container runs as **non-root** (`APP_UID`). |
| **SQL** | Parameterised EF queries; check constraints; concurrency tokens against lost updates. |

---

## Configuration

Copy `.env.example` → `.env` and change secrets for anything beyond local demos.

| Variable | Purpose |
|----------|---------|
| `SA_PASSWORD` | SQL Server `sa` password (Compose) |
| `ConnectionStrings__Default` | API DB connection (`localhost` for `dotnet run`; Compose overrides host to `sqlserver`) |
| `Database__MigrateOnStartup` | Apply EF migrations on boot |
| `Database__SeedOnStartup` | Idempotent demo seed |
| `Jwt__Key` | Token signing key (≥ 32 characters) |
| `Jwt__Issuer` / `Jwt__Audience` / `Jwt__ExpiryMinutes` | From `appsettings.json` (overridable via env) |
| `Seed__AdminEmail` | Seeded admin email |
| `Seed__AdminPassword` | Seeded admin password |
| `Seed__CustomerPassword` | Password for seeded customers |

Inside Compose, `ConnectionStrings__Default` is overridden so the host is the `sqlserver` service name.

---

## Seeded demo data

| Role | Email | Default password (`.env.example`) |
|------|-------|-----------------------------------|
| Admin | `admin@mykids.local` | `Admin_Pass@2026` |
| Customer | `sara@mykids.local` | `Customer_Pass@2026` |
| Customer | `omar@mykids.local` | `Customer_Pass@2026` |

About **15** kids’ products are seeded, including **Last Teddy Bear** with **stock = 1** for the concurrency demo. Seeding is idempotent (skipped if admin/products already exist).

---

## Postman

1. Import [`MyKids.postman_collection.json`](MyKids.postman_collection.json) and [`MyKids.postman_environment.json`](MyKids.postman_environment.json).  
2. Select environment **MyKids Local** (`baseUrl` = `http://localhost:8080`).  
3. Run **Auth → Login customer** then **Login admin** (scripts save `token` / `adminToken`).  
4. Walk folders: Products → Orders → Payments → Admin.

Login / create-order / pay scripts persist `token`, `orderId`, and `paymentId` for the next requests.

---

## Demos (concurrency & payments)

### Last-item race

**Last Teddy Bear** starts with stock `1`. Two customers ordering it at the same time → one **201**, the rest **409**, stock ends at **0**.

```bash
BASE=http://localhost:8080
# Obtain TOKEN1, TOKEN2 (sara / omar) and TEDDY_ID via GET /products?search=Last%20Teddy

curl -s -o /tmp/o1 -w "%{http_code}\n" -X POST "$BASE/orders" \
  -H "Authorization: Bearer $TOKEN1" -H "Content-Type: application/json" \
  -d "{\"items\":[{\"productId\":\"$TEDDY_ID\",\"quantity\":1}]}" &
curl -s -o /tmp/o2 -w "%{http_code}\n" -X POST "$BASE/orders" \
  -H "Authorization: Bearer $TOKEN2" -H "Content-Type: application/json" \
  -d "{\"items\":[{\"productId\":\"$TEDDY_ID\",\"quantity\":1}]}" &
wait
```

### Payment retry

1. Create an order → `POST /payments` → **201**.  
2. Same `POST /payments` again → **200** with the **same** `paymentId`.  
3. Parallel pays on one order still produce a single payment row (`UNIQUE(OrderId)` + order version).

---

## Project layout

```text
MyKids/
├── README.md
├── API.md                          # Endpoint reference
├── MyKids.postman_collection.json
├── MyKids.postman_environment.json
├── start.sh                        # Trainee-safe compose start
├── Dockerfile                      # Multi-stage, non-root, HEALTHCHECK
├── docker-compose.yml              # sqlserver + api
├── .env.example
├── Directory.Build.props
├── MyKids.slnx
└── src/MyKids.Api/
    ├── Program.cs
    ├── Domain/                     # Entities, enums, exceptions
    ├── Features/                   # Auth, Products, Orders, Payments
    ├── Common/                     # Pagination, validation, errors
    └── Infrastructure/             # EF, JWT, health, OpenAPI, HTTP policies
```

---

## Troubleshooting

**Container name / port conflict**

```bash
docker compose down --remove-orphans
docker rm -f $(docker ps -aq --filter name=mykids) 2>/dev/null || true
./start.sh
```

**Changed `SA_PASSWORD` but SQL still uses the old one**  
SQL Server only applies `sa` password on first volume init:

```bash
docker compose down -v --remove-orphans
./start.sh
```

**Apple Silicon / SQL won’t start**  
Enable Docker Desktop → Settings → General → **Use Rosetta for x86/64/amd64 emulation**.

**Auth 401 with seeded users**  
Passwords come from your `.env`. Defaults match `.env.example` only on a fresh volume + fresh `.env`.

**Swagger Authorize**  
Paste the raw `accessToken` only (no `Bearer ` prefix).

---

## License

Private coursework / training repository: https://github.com/a-3562/MyKids
