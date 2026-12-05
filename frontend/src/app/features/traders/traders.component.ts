import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../core/services/api.service';
import { TraderSummary } from '../../core/models';
import { ApiError } from '../../core/interceptors/error.interceptor';

@Component({
  selector: 'app-traders',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './traders.component.html',
  styleUrls: ['./traders.component.css']
})
export class TradersComponent implements OnInit {
  traders: TraderSummary[] = [];
  loading = false;
  error: string | null = null;

  constructor(private readonly api: ApiService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = null;
    this.api.getTraders().subscribe({
      next: (traders) => { this.traders = traders; this.loading = false; },
      error: (err: ApiError) => { this.error = err?.message ?? 'Failed to load traders.'; this.loading = false; }
    });
  }
}
