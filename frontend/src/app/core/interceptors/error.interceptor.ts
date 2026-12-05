import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';

export interface ApiError {
  status: number;
  message: string;
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  return next(req).pipe(
    catchError((error: unknown) => {
      const apiError = toApiError(error);
      return throwError(() => apiError);
    })
  );
};

function toApiError(error: unknown): ApiError {
  if (error instanceof HttpErrorResponse) {
    const message =
      pickMessage(error.error) ||
      (error.status === 0
        ? 'Cannot connect to the server. Please make sure the backend is running.'
        : `Request failed (${error.status}).`);

    return { status: error.status, message };
  }

  return { status: 0, message: 'An unexpected error occurred.' };
}

function pickMessage(payload: unknown): string | null {
  if (!payload) {
    return null;
  }

  if (typeof payload === 'string' && payload.trim()) {
    return payload;
  }

  if (typeof payload === 'object') {
    const record = payload as Record<string, unknown>;
    for (const key of ['detail', 'message', 'title']) {
      const value = record[key];
      if (typeof value === 'string' && value.trim()) {
        return value;
      }
    }
  }

  return null;
}
