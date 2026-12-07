import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription, interval } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { TraderSessionService } from '../../core/services/trader-session.service';
import { Order, Trade, TraderDetails } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';
import { LineChartComponent, LineChartPoint } from '../../shared/components/line-chart/line-chart.component';

interface PortfolioSnapshot {
  t: string;
  v: number;
}

interface Notice {
  type: 'success' | 'error';
  text: string;
}

// Initial starting cash from backend/data/BurseJson.json (fallback when no local baseline was captured).
const SEED_INITIAL_CASH: Record<string, number> = {
  '1': 10000,
  '2': 200000,
  '3': 3000,
  '4': 40000,
  '5': 500000,
  '6': 60000,
  '7': 70000,
  '8': 80,
  '9': 8000000,
  '10': 5000000,
  '11': 987654321,
  '12': 1234567,
  '13': 4567890,
  '14': 1000000,
  '15': 100000,
  '16': 50000,
  '17': 17000,
  '18': 5000000,
  '19': 3000000,
  '20': 100000
};

@Component({
  selector: 'app-personal',
  standalone: true,
  imports: [CommonModule, LineChartComponent],
  templateUrl: './personal.component.html',
  styleUrls: ['./personal.component.css']
})
export class PersonalComponent implements OnInit, OnDestroy {
  details: TraderDetails | null = null;
  trades: Trade[] = [];
  loading = false;
  error: string | null = null;
  notice: Notice | null = null;
  cancellingOrderId: string | null = null;

  private refreshSub?: Subscription;

  constructor(
    private readonly api: ApiService,
    private readonly session: TraderSessionService
  ) {}

  ngOnInit(): void {
    this.load(true);
    this.refreshSub = interval(5000).subscribe(() => this.load(false));
  }

  ngOnDestroy(): void {
    this.refreshSub?.unsubscribe();
  }

  load(showLoading = true): void {
    const traderId = this.session.traderId;
    if (!traderId) {
      this.error = 'No logged-in trader found.';
      return;
    }

    if (showLoading) {
      this.loading = true;
    }
    this.error = null;

    this.api.getTraderDetails(traderId).subscribe({
      next: (details) => {
        this.details = details;
        this.session.ensureInitialCashBaseline(details);
        this.recordPortfolioSnapshot(details);
        this.loadTrades(traderId);
      },
      error: (err: ApiError) => {
        this.error = err?.message ?? 'Failed to load trader details.';
        this.loading = false;
      }
    });
  }

  private loadTrades(traderId: string): void {
    this.api.getTraderTrades(traderId).subscribe({
      next: (trades) => {
        this.trades = trades;
        this.loading = false;
      },
      error: (err: ApiError) => {
        this.error = err?.message ?? 'Failed to load trades.';
        this.loading = false;
      }
    });
  }

  canCancel(order: Order): boolean {
    const traderId = this.session.traderId;
    return !!traderId && order.traderId === traderId && (order.status === 'Pending' || order.status === 'PartiallyFilled');
  }

  cancelOrder(order: Order): void {
    const traderId = this.session.traderId;
    if (!traderId || !this.canCancel(order)) return;

    this.cancellingOrderId = order.id;
    this.notice = null;

    const request$ = order.side === 'Buy'
      ? this.api.cancelBuyOrder(order.id, traderId)
      : this.api.cancelSellOrder(order.id, traderId);

    request$.subscribe({
      next: (cancelled) => {
        this.cancellingOrderId = null;
        this.notice = { type: 'success', text: `${cancelled.side} order #${cancelled.id} cancelled.` };
        this.load(false);
      },
      error: (err: ApiError) => {
        this.cancellingOrderId = null;
        this.notice = { type: 'error', text: err?.message ?? 'Failed to cancel order.' };
      }
    });
  }

  get holdingsMarketValue(): number {
    if (!this.details) return 0;
    return this.details.holdings.reduce((sum, h) => sum + h.marketValue, 0);
  }

  get portfolioValue(): number {
    if (!this.details) return 0;
    return this.details.cash + this.holdingsMarketValue;
  }

  get initialCash(): number | null {
    if (!this.details) return null;
    const stored = this.session.getInitialCashBaseline(this.details.id);
    if (stored !== null) return stored;
    const seed = SEED_INITIAL_CASH[this.details.id];
    return seed !== undefined ? seed : null;
  }

  get initialCashSource(): string {
    if (!this.details) return '';
    const stored = this.session.getInitialCashBaseline(this.details.id);
    if (stored !== null) return 'captured baseline';
    if (SEED_INITIAL_CASH[this.details.id] !== undefined) return 'seed data (market open)';
    return 'unavailable';
  }

  get profitLoss(): number | null {
    const initial = this.initialCash;
    if (initial === null) return null;
    return this.portfolioValue - initial;
  }

  get profitLossPercent(): number | null {
    const initial = this.initialCash;
    const pnl = this.profitLoss;
    if (initial === null || pnl === null || initial === 0) return null;
    return (pnl / initial) * 100;
  }

  get portfolioChartPoints(): LineChartPoint[] {
    if (!this.details) return [];
    return this.getPortfolioSnapshots(this.details.id).map((s) => ({
      label: this.shortTime(s.t),
      value: s.v
    }));
  }

  private recordPortfolioSnapshot(details: TraderDetails): void {
    const key = this.snapshotKey(details.id);
    const snapshots = this.getPortfolioSnapshots(details.id);
    const value = details.cash + details.holdings.reduce((sum, h) => sum + h.marketValue, 0);
    const last = snapshots[snapshots.length - 1];

    // Avoid flooding identical consecutive snapshots.
    if (last && Math.abs(last.v - value) < 0.0001) {
      return;
    }

    snapshots.push({ t: new Date().toISOString(), v: value });
    const trimmed = snapshots.slice(-20);
    localStorage.setItem(key, JSON.stringify(trimmed));
  }

  private getPortfolioSnapshots(traderId: string): PortfolioSnapshot[] {
    try {
      const raw = localStorage.getItem(this.snapshotKey(traderId));
      if (!raw) return [];
      const parsed = JSON.parse(raw) as PortfolioSnapshot[];
      if (!Array.isArray(parsed)) return [];
      return parsed
        .filter(p => p && typeof p.t === 'string' && typeof p.v === 'number' && Number.isFinite(p.v))
        .slice(-20);
    } catch {
      return [];
    }
  }

  private snapshotKey(traderId: string): string {
    return `burse.portfolioSnapshots.${traderId}`;
  }

  private shortTime(value: string): string {
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return '';
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
  }

  formatSigned(value: number): string {
    const sign = value > 0 ? '+' : '';
    return sign + value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}
