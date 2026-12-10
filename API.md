# MyKids API reference

Base URL (Docker): `http://localhost:8080`  
Base URL (local): `http://localhost:5114`  
Interactive docs: `/swagger`  
OpenAPI document: `/openapi/v1.json`

Authenticate with `Authorization: Bearer <accessToken>` from `POST /auth/login` only.

## Auth

| Method | Path | Auth | Notes |
|--------|------|------|-------|
| POST | `/auth/register` | Public | Creates a Customer; returns the user (**no token**). Then call login. Rate limited. |
| POST | `/auth/login` | Public | Returns JWT. Rate limited. |
| GET | `/auth/me` | Bearer | Current user. |

### Register body
```json
{ "email": "new@example.com", "password": "Customer_Pass@2026", "fullName": "New Customer" }
```

### Login body
```json
{ "email": "sara@mykids.local", "password": "Customer_Pass@2026" }
```

## Products

| Method | Path | Auth | Notes |
|--------|------|------|-------|
| GET | `/products` | Public | Search, filters, sort, pagination. |
| GET | `/products/{id}` | Public | Active product only. |
| POST | `/products` | Admin | Create (+ optional initial stock). |
| PATCH | `/products/{id}` | Admin | Partial update (not PUT). |
| DELETE | `/products/{id}` | Admin | Soft delete. |
| POST | `/products/{id}/stock` | Admin | Adjust stock; never below 0. |
| GET | `/products/{id}/inventory-history` | Admin | Stock change history. |

### List query
`page`, `pageSize`, `search`, `category`, `minPrice`, `maxPrice`, `inStock`, `sortBy` (`Name` \| `PriceAsc` \| `PriceDesc` \| `Newest`)

### Create body
```json
{
  "name": "Wooden Train Set",
  "description": "Classic wooden train.",
  "category": "Toys",
  "price": 29.99,
  "initialStock": 25
}
```

### Stock adjust body
```json
{ "quantityChange": 10, "reason": "Restock" }
```
`reason`: `InitialStock` \| `Restock` \| `Manual` \| `OrderPlaced` \| `OrderCancelled`

## Orders

| Method | Path | Auth | Notes |
|--------|------|------|-------|
| POST | `/orders` | Customer | Reserves stock; status `Pending`. |
| GET | `/orders` | Customer | Own orders. |
| GET | `/orders/{id}` | Customer/Admin | Owner or admin; others get 404. |
| POST | `/orders/{id}/cancel` | Customer/Admin | Pending only; restores stock. |
| GET | `/admin/orders` | Admin | All orders; filter `status`, `customerId`. |

### Create body
```json
{
  "items": [
    { "productId": "<guid>", "quantity": 1 }
  ]
}
```
Prices come from the database. Insufficient stock → **409**.

## Payments

| Method | Path | Auth | Notes |
|--------|------|------|-------|
| POST | `/payments` | Customer | Body `{ "orderId" }`; amount = order total. |
| GET | `/payments/{id}` | Customer/Admin | Owner or admin. |

- First success → **201**, order becomes `Paid`.
- Retry on already-Paid order → **200** with the same payment (idempotent).
- Cancelled/Failed order → **409**.

## Health

| Method | Path | Auth | Notes |
|--------|------|------|-------|
| GET | `/health/live` | Public | Process up. |
| GET | `/health/ready` | Public | SQL Server reachable. |

Excluded from rate limiting.

## Common status codes

| Code | Meaning |
|------|---------|
| 400 | Validation failed |
| 401 | Missing/invalid token |
| 403 | Wrong role |
| 404 | Not found (or hidden by ownership) |
| 409 | Conflict (stock, state, duplicate email) |
| 429 | Rate limited (5 requests/minute per IP; auth endpoints use the same limit) |

## Demo: last-item race

Seeded product **Last Teddy Bear** starts with stock `1`.

```bash
# After logging in as two customers, create two parallel orders for that product id:
curl -s -o /tmp/o1 -w "%{http_code}\n" -X POST "$BASE/orders" \
  -H "Authorization: Bearer $TOKEN1" -H "Content-Type: application/json" \
  -d "{\"items\":[{\"productId\":\"$TEDDY_ID\",\"quantity\":1}]}" &
curl -s -o /tmp/o2 -w "%{http_code}\n" -X POST "$BASE/orders" \
  -H "Authorization: Bearer $TOKEN2" -H "Content-Type: application/json" \
  -d "{\"items\":[{\"productId\":\"$TEDDY_ID\",\"quantity\":1}]}" &
wait
```

Expect one **201** and one **409**; product stock becomes `0`.
