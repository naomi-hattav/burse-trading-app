import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../core/services/api.service';
import { TraderSessionService } from '../../core/services/trader-session.service';
import { Trade, TraderDetails } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';

@Component({
  selector: 'app-personal',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './personal.component.html',
  styleUrls: ['./personal.component.css']
})
export class PersonalComponent implements OnInit {
  details: TraderDetails | null = null;
  trades: Trade[] = [];
  loading = false;
  error: string | null = null;

  constructor(
    private readonly api: ApiService,
    private readonly session: TraderSessionService
  ) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    const traderId = this.session.traderId;
    if (!traderId) {
      this.error = 'No logged-in trader found.';
      return;
    }

    this.loading = true;
    this.error = null;

    this.api.getTraderDetails(traderId).subscribe({
      next: (details) => {
        this.details = details;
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
}
