# Burse Trading Backend

## 1. Architecture

- **`Burse.Domain`**: Core entities (`Share`, `Trader`, `Order`, `Trade`, `Holding`) and enums (`OrderSide`, `OrderStatus`) with basic domain rules.
- **`Burse.Application`**: Business logic/services for order placement/cancellation, matching, trader/market queries, and DTOs/interfaces.
- **`Burse.Infrastructure`**: Loads `BurseJson.json`, provides thread-safe in-memory exchange state, and runs periodic background price updates.
- **`Burse.WebApi`**: REST API controllers, Swagger/OpenAPI, structured logging, and CORS (Angular client).
- **`Burse.Tests`**: xUnit tests for seeding, order validation/matching, trading rules, and query behavior.

## 2. How to Run & Test

From the `backend/` directory:

```powershell
dotnet restore Burse.sln
dotnet run --project src/Burse.WebApi
```

- Swagger UI (Development): `http://localhost:5155/swagger` (or `https://localhost:7181/swagger` per `launchSettings.json`).

Run tests:

```powershell
dotnet test
```

## 3. API Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/market/shares` | Get all shares (current state) |
| GET | `/api/market/shares/{shareId}` | Get share details (share + open orders + last 10 trades) |
| GET | `/api/traders` | Get all traders (id, name) |
| GET | `/api/traders/{traderId}` | Get trader details (open orders, holdings, cash) |
| GET | `/api/traders/{traderId}/trades` | Get trader's last 8 trades |
| POST | `/api/orders/buy` | Place a buy order |
| POST | `/api/orders/sell` | Place a sell order |
| DELETE | `/api/orders/buy/{orderId}?traderId=...` | Cancel a buy order |
| DELETE | `/api/orders/sell/{orderId}?traderId=...` | Cancel a sell order |

Place-order body (`limitPrice` optional, defaults to current share price):
```json
{ "traderId": "1", "shareId": "1", "quantity": 10, "limitPrice": 230 }
```

## 4. Assumptions & Interpretations

- **Initial liquidity:** On startup, each share from `BurseJson.json` is seeded with one exchange sell order (`traderId: "exchange"`) at its initial `currentPrice` and `amount`.
- **Matching rule:** Price-compatible orders from different traders match by price-time priority (buys: lowest sell first; sells: highest buy first; FIFO within price). Trades execute at the resting order price.
- **Single-side rule:** A trader cannot have an active (`Pending`/`PartiallyFilled`) buy and sell order on the same share at the same time.
- **Funds/holdings safety:** Buy placement checks available cash (minus reserved open buys); sell placement checks available holdings (minus reserved open sells). Partial/full fills are supported.
- **Price updates:** A configurable background service periodically simulates external market events and applies bounded random price ticks; executed trades also update the share price to the execution price. State is in-memory (reset on restart).