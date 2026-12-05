import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TraderSessionService } from '../../core/services/trader-session.service';
import { ApiError } from '../../core/interceptors/error.interceptor';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.css']
})
export class LoginComponent {
  traderId = '';
  loading = false;
  error: string | null = null;

  constructor(
    private readonly session: TraderSessionService,
    private readonly router: Router
  ) {}

  submit(): void {
    const value = this.traderId.trim();
    if (!value) {
      this.error = 'Please enter a Trader ID.';
      return;
    }

    this.loading = true;
    this.error = null;

    this.session.login(value).subscribe({
      next: () => {
        this.loading = false;
        this.router.navigate(['/market']);
      },
      error: (err: ApiError) => {
        this.loading = false;
        this.error = err?.status === 404
          ? `Trader "${value}" was not found. Please check the ID and try again.`
          : (err?.message ?? 'Login failed.');
      }
    });
  }
}
