import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, catchError, map, of, tap } from 'rxjs';
import { TraderDetails, TraderSummary } from '../models';
import { ApiService } from './api.service';

const STORAGE_KEY = 'burse.traderId';
const BASELINE_CASH_PREFIX = 'burse.initialCash.';

@Injectable({ providedIn: 'root' })
export class TraderSessionService {
  private readonly traderIdSubject = new BehaviorSubject<string | null>(this.readStoredTraderId());
  private readonly traderSubject = new BehaviorSubject<TraderSummary | null>(null);

  readonly traderId$ = this.traderIdSubject.asObservable();
  readonly trader$ = this.traderSubject.asObservable();

  constructor(private readonly api: ApiService) {}

  get traderId(): string | null {
    return this.traderIdSubject.value;
  }

  get trader(): TraderSummary | null {
    return this.traderSubject.value;
  }

  isLoggedIn(): boolean {
    return !!this.traderIdSubject.value;
  }

  /** Validates the trader exists, stores the session, and loads the trader name. */
  login(traderId: string): Observable<TraderDetails> {
    const normalized = traderId.trim();
    return this.api.getTraderDetails(normalized).pipe(
      tap((details) => {
        localStorage.setItem(STORAGE_KEY, details.id);
        this.traderIdSubject.next(details.id);
        this.traderSubject.next({ id: details.id, name: details.name });
        this.ensureInitialCashBaseline(details);
      })
    );
  }

  /** Restores the trader name from API using the stored id. Clears invalid stored sessions. */
  restoreSession(): Observable<boolean> {
    const traderId = this.traderIdSubject.value;
    if (!traderId) {
      return of(false);
    }

    return this.api.getTraderDetails(traderId).pipe(
      tap((details) => {
        this.traderSubject.next({ id: details.id, name: details.name });
        this.ensureInitialCashBaseline(details);
      }),
      map(() => true),
      catchError(() => {
        this.clearSession();
        return of(false);
      })
    );
  }

  logout(): void {
    this.clearSession();
  }

  refreshTraderName(): void {
    const traderId = this.traderIdSubject.value;
    if (!traderId) {
      return;
    }

    this.api.getTraderDetails(traderId).subscribe({
      next: (details) => {
        this.traderSubject.next({ id: details.id, name: details.name });
        this.ensureInitialCashBaseline(details);
      },
      error: () => {
        // Keep session; UI can retry.
      }
    });
  }

  getInitialCashBaseline(traderId: string): number | null {
    const raw = localStorage.getItem(BASELINE_CASH_PREFIX + traderId);
    if (raw == null || raw === '') return null;
    const value = Number(raw);
    return Number.isFinite(value) ? value : null;
  }

  /**
   * Stores initial cash baseline once per trader (clean local capture).
   * Used for P&L display when backend does not expose initial cash.
   */
  ensureInitialCashBaseline(details: TraderDetails): void {
    const existing = this.getInitialCashBaseline(details.id);
    if (existing !== null) {
      return;
    }
    // Only auto-capture when the account looks untouched (no holdings, no open orders).
    // Otherwise leave unset so the UI can use a known seed fallback / explicit baseline.
    if (details.holdings.length === 0 && details.openOrders.length === 0) {
      localStorage.setItem(BASELINE_CASH_PREFIX + details.id, String(details.cash));
    }
  }

  setInitialCashBaseline(traderId: string, value: number): void {
    localStorage.setItem(BASELINE_CASH_PREFIX + traderId, String(value));
  }

  private clearSession(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.traderIdSubject.next(null);
    this.traderSubject.next(null);
  }

  private readStoredTraderId(): string | null {
    const value = localStorage.getItem(STORAGE_KEY);
    return value && value.trim() ? value.trim() : null;
  }
}
