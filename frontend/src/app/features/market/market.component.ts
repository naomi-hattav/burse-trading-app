import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../core/services/api.service';
import { Share } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';

@Component({
  selector: 'app-market',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './market.component.html',
  styleUrls: ['./market.component.css']
})
export class MarketComponent implements OnInit {
  shares: Share[] = [];
  loading = false;
  error: string | null = null;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;
    this.api.getShares().subscribe({
      next: (shares) => {
        this.shares = shares;
        this.loading = false;
      },
      error: (err: ApiError) => {
        this.error = err?.message ?? 'Failed to load shares.';
        this.loading = false;
      }
    });
  }
}
