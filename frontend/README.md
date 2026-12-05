# Burse Trading Frontend

Angular 16 (standalone) client for the Burse trading backend.

## 1. Architecture & Folder Structure

- **`src/app/core/`**: Shared infrastructure — typed DTO models, `ApiService` (backend HTTP calls), `TraderSessionService` (login/session state), API error interceptor, and auth/guest route guards.
- **`src/app/features/`**: Screen components — `login` (trader login), `shell` (top nav/layout), `market` (shares + share detail/actions), `traders` (traders directory), `personal` (personal area).
- **`src/app/shared/`**: Reusable UI — `components/line-chart` (lightweight custom SVG chart used for price/portfolio charts).

## 2. How to Run

From the `frontend/` directory:

```bash
npm install
npm start
```

- `npm start` runs `ng serve` (you can also run `npx ng serve`).
- Open the app at: `http://localhost:4200/`.
- Build check: `npm run build`.

**Backend connection:** the frontend calls the .NET API at `http://localhost:5155/api` (configured in `src/environments/environment.ts`). Start the backend first from `backend/`:

```powershell
dotnet run --project src/Burse.WebApi
```

## 3. Screens & How to Use the UI

- **Login & Logout:** On entry, enter a Trader ID on `/login`. The app validates it via the backend (`GET /api/traders/{id}`), then saves the trader session in browser `localStorage` (`burse.traderId`) so it persists across reloads/visits until you click **Logout** (`התנתק`) in the top bar.
- **Main Market & Share Details (`/market`):** View all current shares (auto-refreshes every 5s, plus manual Refresh). Click a share to inspect its live price, open buy/sell orders, last 10 trades, and price chart (based on recent executed trades). From the detail panel, place Buy/Sell orders (quantity + limit price) or cancel your own open orders. The UI validates available cash/holdings and enforces the rule that a trader cannot have active buy and sell orders on the same share at the same time (backend also enforces).
- **Traders Directory (`/traders`):** Navigate from the top bar to view all registered traders (ID + name).
- **Personal Area (`/personal`):** View your current cash, holdings (with current market value), open orders, last 8 trades, and total Profit/Loss since market open.

## 4. Assumptions & Interpretations

- **P&L formula:** `P&L = (current cash + current market value of holdings) - initial starting cash`. Initial cash is not exposed by a backend endpoint, so the UI uses a locally captured baseline when available and falls back to known seed initial-cash values from `backend/data/BurseJson.json` (source shown in UI).
- **Price chart data:** Share chart points are the share’s recent executed trades sorted chronologically (execution price over time/sequence); it updates when share data refreshes.
- **Portfolio chart:** Personal view includes a compact local portfolio-value snapshot chart (cash + holdings market value), stored per trader in `localStorage` during refreshes.
- **Freshness model:** UI uses polling every 5 seconds plus manual Refresh buttons (no SignalR/WebSockets). API errors/successes are shown as inline banners.
