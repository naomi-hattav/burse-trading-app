import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';
import { LoginComponent } from './features/login/login.component';
import { ShellComponent } from './features/shell/shell.component';
import { MarketComponent } from './features/market/market.component';
import { TradersComponent } from './features/traders/traders.component';
import { PersonalComponent } from './features/personal/personal.component';

export const routes: Routes = [
  {
    path: 'login',
    component: LoginComponent,
    canActivate: [guestGuard]
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: 'market', component: MarketComponent },
      { path: 'traders', component: TradersComponent },
      { path: 'personal', component: PersonalComponent },
      { path: '', pathMatch: 'full', redirectTo: 'market' }
    ]
  },
  { path: '**', redirectTo: 'market' }
];
