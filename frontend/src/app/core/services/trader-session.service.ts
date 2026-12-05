import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable, catchError, map, of, tap } from 'rxjs';
import { TraderDetails, TraderSummary } from '../models';
import { ApiService } from './api.service';

const STORAGE_KEY = 'burse.traderId';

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
      next: (details) => this.traderSubject.next({ id: details.id, name: details.name }),
      error: () => {
        // Keep session; UI can retry.
      }
    });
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
