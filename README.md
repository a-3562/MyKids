# MyKids API

E-commerce backend for products, inventory, orders and payments (.NET 10 + SQL Server).

## Quick start (Docker)

Needs [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Docker Engine + Compose v2).

```bash
git clone <this-repo-url>
cd MyKids
cp .env.example .env
docker compose up --build
```

Wait until `mykids-api` is healthy, then open:

- Swagger UI: http://localhost:8080/swagger
- Live: http://localhost:8080/health/live
- Ready: http://localhost:8080/health/ready

Use **`docker compose up --build`** (not `docker compose run`). `up` builds the image, starts SQL Server, waits until it is healthy, then starts the API.

Stop with `Ctrl+C`, or in another terminal: `docker compose down`.  
Reset the database volume: `docker compose down -v`.

### Seeded accounts

Passwords come from `.env` (defaults match `.env.example`):

| Role     | Email               | Password (default)   |
|----------|---------------------|----------------------|
| Admin    | `admin@mykids.local`| `Admin_Pass@2026`    |
| Customer | `sara@mykids.local` | `Customer_Pass@2026` |
| Customer | `omar@mykids.local` | `Customer_Pass@2026` |

In Swagger: `POST /auth/login` → copy `accessToken` → **Authorize** → paste the token (without the word `Bearer`).

### Apple Silicon

SQL Server runs as `linux/amd64` through Rosetta. Enable Rosetta for x86/64 containers in Docker Desktop if the SQL container fails to start.

## Local run (optional)

With SQL Server already up (`docker compose up -d sqlserver`):

```bash
cp .env.example .env   # if you have not already
dotnet run --project src/MyKids.Api --launch-profile http
```

API: http://localhost:5114/swagger

## Configuration

All settings are environment variables (see `.env.example`). Important ones:

| Variable | Purpose |
|----------|---------|
| `SA_PASSWORD` | SQL Server `sa` password (compose) |
| `ConnectionStrings__Default` | API database connection |
| `Jwt__Key` | JWT signing key (min 32 characters) |
| `Seed__*` | Demo admin/customer passwords |

Inside Compose, the API connection host is overridden to `sqlserver` automatically.
