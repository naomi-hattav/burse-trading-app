import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { TraderSessionService } from '../services/trader-session.service';

export const authGuard: CanActivateFn = () => {
  const session = inject(TraderSessionService);
  const router = inject(Router);

  if (session.isLoggedIn()) {
    return true;
  }

  return router.createUrlTree(['/login']);
};

export const guestGuard: CanActivateFn = () => {
  const session = inject(TraderSessionService);
  const router = inject(Router);

  if (!session.isLoggedIn()) {
    return true;
  }

  return router.createUrlTree(['/market']);
};
