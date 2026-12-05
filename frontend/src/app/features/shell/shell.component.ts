import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { TraderSessionService } from '../../core/services/trader-session.service';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
  styleUrls: ['./shell.component.css']
})
export class ShellComponent implements OnInit {
  readonly trader$ = this.session.trader$;
  readonly traderId$ = this.session.traderId$;

  constructor(
    private readonly session: TraderSessionService,
    private readonly router: Router
  ) {}

  ngOnInit(): void {
    if (this.session.isLoggedIn() && !this.session.trader) {
      this.session.restoreSession().subscribe((ok) => {
        if (!ok) {
          this.router.navigate(['/login']);
        }
      });
    }
  }

  logout(): void {
    this.session.logout();
    this.router.navigate(['/login']);
  }
}
