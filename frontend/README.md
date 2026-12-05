# Burse Trading Frontend

Angular 16 (standalone components) frontend for the Burse trading backend.

## 1. Structure

- **`src/app/core/`**: App infrastructure.
  - `models/`: Typed DTOs matching backend contracts (`Share`, `ShareDetails`, `Order`, `Trade`, `TraderDetails`, etc.).
  - `services/api.service.ts`: Typed HTTP wrapper for all backend endpoints.
  - `services/trader-session.service.ts`: Trader login/session state.
  - `interceptors/error.interceptor.ts`: Normalizes API errors into user-friendly messages.
  - `guards/auth.guard.ts`: Route guards (`authGuard`, `guestGuard`).
- **`src/app/features/`**: Main screens.
  - `login/`: Trader ID login (validated via API).
  - `shell/`: Top navigation (Market/Shares, Traders, Personal Area), current trader name/ID, logout (`התנתק`).
  - `market/`: Live shares table (auto-refresh + manual refresh), share detail panel (share data, open buy/sell orders, last 10 trades), buy/sell order forms, cancel own open orders, UI validation, and a price/trade-history SVG chart (bonus).
  - `traders/`: Traders list (name + ID).
  - `personal/`: Trader cash, holdings with current market value, open orders, last 8 trades, total P&L, and a compact portfolio-value progression chart (bonus).
- **`src/app/shared/`**: Reusable UI.
  - `components/line-chart/`: Lightweight custom SVG line chart component (no external chart library).

Routes: `/login`, `/market` (default), `/traders`, `/personal`.

## 2. How to Run

Prerequisites: Node.js/npm and the .NET backend running.

```bash
cd frontend
npm install
npm start
```

- App URL: `http://localhost:4200/` (Angular dev server, default).
- `npm start` runs `ng serve` (configured in `package.json`).
- Production build: `npm run build`.

### Backend connection

- API base URL is configured in `src/environments/environment.ts`:
  - `http://localhost:5155/api`
- The frontend expects the backend routes used by `ApiService` (market shares/details, traders, trader trades, place/cancel buy & sell orders).
- Start the backend first (`dotnet run --project src/Burse.WebApi` from `backend/`); backend CORS allows `http://localhost:4200`.

## 3. Assumptions & Interpretations

- **Trader session:** The user enters a Trader ID on `/login`; the app validates it via `GET /api/traders/{id}`. The logged-in trader ID is stored in `localStorage` (`burse.traderId`) and restored on refresh until logout (`התנתק`), which clears the session.
- **Route protection:** Unauthenticated users are redirected to `/login`; authenticated users are redirected away from `/login` to the main app.
- **Order actions/validation (UI):** Buy/sell forms send `limitPrice` and quantity to the backend. The UI pre-checks available cash (cash minus reserved open buy amounts), available holdings (holdings minus reserved open sell quantities), and blocks placing both an active buy and active sell on the same share. Backend remains the source of truth for validation/matching.
- **P&L calculation:** `P&L = (current cash + current market value of holdings) - initial starting cash`. Initial cash is not exposed by a backend endpoint, so the app uses a clean local baseline when available (`localStorage`, captured for untouched accounts) and falls back to the known seed initial-cash values from `backend/data/BurseJson.json`; the source is shown in the Personal view.
- **Share price chart:** Built from the selected share's recent executed trades (`recentTrades`) sorted chronologically, plotting execution price over time/sequence. It refreshes with the share detail (auto-refresh every 5s + manual refresh).
- **Portfolio chart:** A compact local snapshot chart (portfolio value = cash + holdings market value) recorded per trader in `localStorage` during Personal view refreshes; it is a lightweight client-side progression view, not backend historical data.
- **Real-time updates:** The UI uses periodic polling (5s) plus manual refresh buttons; it does not use SignalR/WebSockets.
