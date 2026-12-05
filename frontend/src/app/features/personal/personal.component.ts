import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription, interval } from 'rxjs';
import { ApiService } from '../../core/services/api.service';
import { TraderSessionService } from '../../core/services/trader-session.service';
import { Trade, TraderDetails } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';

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
  imports: [CommonModule],
  templateUrl: './personal.component.html',
  styleUrls: ['./personal.component.css']
})
export class PersonalComponent implements OnInit, OnDestroy {
  details: TraderDetails | null = null;
  trades: Trade[] = [];
  loading = false;
  error: string | null = null;
  notice: string | null = null;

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

  formatSigned(value: number): string {
    const sign = value > 0 ? '+' : '';
    return sign + value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  }
}
