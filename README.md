# Burse Trading App

Stock exchange simulation with a .NET backend (Clean Architecture) and an Angular frontend. The system seeds shares/traders from JSON, supports buy/sell order placement and matching, exposes REST APIs, and provides a trader UI for market trading and personal portfolio tracking.

## 1. System Overview & Repository Structure

- **`backend/`** — .NET 9 solution (`Burse.sln`) using Clean Architecture:
  - `src/Burse.Domain` — core entities/enums.
  - `src/Burse.Application` — trading/matching/query logic, DTOs, interfaces.
  - `src/Burse.Infrastructure` — `BurseJson.json` loading, thread-safe in-memory state, periodic price updates.
  - `src/Burse.WebApi` — REST controllers, Swagger/OpenAPI, logging, CORS.
  - `tests/Burse.Tests` — xUnit tests (Domain/Application/Infrastructure).
  - Details: [`backend/README.md`](backend/README.md)
- **`frontend/`** — Angular 16 standalone client (`core/`, `features/`, `shared/`) for login/session, market trading, traders list, and personal P&L views.
  - Details: [`frontend/README.md`](frontend/README.md)
- **`backend/data/BurseJson.json`** — seed data (shares + traders).

## 2. Prerequisites & How to Run the Full Application

**Prerequisites:** .NET SDK 9.x, Node.js + npm (frontend was built/verified with Node 16.20.2/npm 8.19.4), modern browser.

### 1) Run backend unit tests

```powershell
cd backend
dotnet test
```

### 2) Start the .NET Web API

```powershell
cd backend
dotnet run --project src/Burse.WebApi
```

- API base URL: `http://localhost:5155/api`
- Swagger UI (Development): `http://localhost:5155/swagger`

### 3) Start the Angular frontend

```bash
cd frontend
npm install
npm start
```

- `npm start` runs `ng serve`.
- Open: `http://localhost:4200/`
- Frontend API URL is configured in `frontend/src/environments/environment.ts` (`http://localhost:5155/api`).

## 3. Backend Capabilities & API Summary

- **Seeding (`BurseJson.json`):** On startup, backend loads shares and traders from `backend/data/BurseJson.json` (default `Data/BurseJson.json`). It also creates initial exchange liquidity by seeding one exchange sell order per share (`traderId: "exchange"`) at the share’s initial `currentPrice` and `amount`.
- **Order matching & rules:** Supports place/cancel buy and sell orders. Validates trader/share existence, positive quantity/price, sufficient available cash (minus reserved open buys) and holdings (minus reserved open sells), and blocks a trader from having active buy and sell orders on the same share simultaneously. Compatible orders from different traders match by price-time priority (FIFO within price); trades execute at the resting order price, support partial/full fills, update cash/holdings/share `currentPrice`, and record trades.
- **Background price updates:** A configurable hosted service periodically simulates external market events and applies bounded random price ticks (in-memory state, reset on restart).

| Method | Route | Description |
|---|---|---|
| GET | `/api/market/shares` | All shares (current state) |
| GET | `/api/market/shares/{shareId}` | Share details (share + open orders + last 10 trades) |
| GET | `/api/traders` | All traders (id, name) |
| GET | `/api/traders/{traderId}` | Trader details (cash, holdings, open orders) |
| GET | `/api/traders/{traderId}/trades` | Trader’s last 8 trades |
| POST | `/api/orders/buy` | Place buy order |
| POST | `/api/orders/sell` | Place sell order |
| DELETE | `/api/orders/buy/{orderId}?traderId=...` | Cancel buy order |
| DELETE | `/api/orders/sell/{orderId}?traderId=...` | Cancel sell order |

Place-order body (`limitPrice` optional): `{ "traderId": "1", "shareId": "1", "quantity": 10, "limitPrice": 230 }`

## 4. Frontend Screens & How to Use the UI (User Guide)

- **Login & Session Persistence:** Open the app and enter a Trader ID (valid IDs are defined in `backend/data/BurseJson.json`, e.g. `1`–`20`). The ID is validated via the backend; on success the session is saved in browser `localStorage` (`burse.traderId`) and restored across refreshes/visits until you click **Logout** (`התנתק`) in the top bar.
- **Market & Share Trading View (`/market`):** Browse all shares and current prices (auto-refresh every 5s + manual Refresh). Click a share to inspect live share data, open orders, last 10 trades, and a price chart (bonus). Place Buy/Sell orders (quantity + limit price) or cancel your own open orders. The UI blocks invalid input and enforces available cash/holdings and the rule forbidding simultaneous active buy and sell orders on the same share; backend validation/matching remains authoritative.
- **Traders Directory (`/traders`):** Navigate from the top bar to view all registered traders (name + ID).
- **Personal Area (`/personal`):** View your last 8 executed trades, current cash/holdings (with market value), open orders, and total Profit/Loss since market open.

## 5. Assumptions & Interpretations (Open Specification Points)

- **Trade execution price:** Matches execute at the resting order’s price (price-time priority).
- **Matching priority:** Compatible buys/sells match across different traders only; buys prefer lowest sell price, sells prefer highest buy price, FIFO within the same price level.
- **Partial/full fills:** Orders may be partially filled; remaining quantity stays active until filled/cancelled.
- **Single-side-per-share rule:** A trader cannot hold an active (`Pending`/`PartiallyFilled`) buy and active sell on the same share at the same time.
- **Funds/holdings reservation:** Buy placement reserves cash by open buy orders; sell placement reserves quantity by open sell orders.
- **Initial exchange liquidity:** Each seeded share starts with one exchange sell order (`traderId: "exchange"`) at initial seed price/amount.
- **Price updates:** Background service periodically applies small bounded random ticks (configurable); executed trades also set share price to execution price. State is in-memory (restart resets to seed).
- **P&L formula (frontend):** `P&L = (current cash + current market value of holdings) - initial starting cash`. Initial cash is not exposed by backend API; frontend uses a local captured baseline when available and falls back to known seed initial-cash values from `backend/data/BurseJson.json` (source shown in UI).
- **Chart data (frontend):** Share chart uses recent executed trades sorted chronologically; personal portfolio chart uses local portfolio-value snapshots captured during Personal view refreshes (client-side only).
