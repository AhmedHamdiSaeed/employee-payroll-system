import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ApiProblemError, ProblemDetails } from '../models/problem-details.models';
import { AuthService } from '../services/auth.service';
import { ToastService } from '../services/toast.service';

export const problemDetailsInterceptor: HttpInterceptorFn = (req, next) => {
  const toast = inject(ToastService);
  const authService = inject(AuthService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      const rawBody = error.error;
      const isProblemJson =
        rawBody &&
        typeof rawBody === 'object' &&
        ('title' in rawBody || 'detail' in rawBody || 'errors' in rawBody);

      const isProxyOrNetworkDown =
        error.status === 0 || (!isProblemJson && (error.status === 500 || error.status === 502 || error.status === 504));

      const problem: ProblemDetails = isProblemJson
        ? (rawBody as ProblemDetails)
        : {
            status: error.status || 503,
            title: isProxyOrNetworkDown ? 'Backend API Unavailable' : (error.statusText || 'Network Error'),
            detail: isProxyOrNetworkDown
              ? 'Unable to reach the Payroll API server (expected on http://localhost:5050). Start the backend API and try again.'
              : error.message
          };

      if (problem.status === undefined) {
        problem.status = error.status;
      }

      const apiError = new ApiProblemError(problem);

      if (error.status === 401 && !req.url.includes('/auth/login')) {
        toast.warning('Session Expired', 'Please sign in again to continue.');
        authService.logout(true);
      } else if (error.status !== 422) {
        // 422 business rule errors on payslips are rendered inline cleanly; other errors also toast.
        toast.error(apiError.title, apiError.detail);
      }

      return throwError(() => apiError);
    })
  );
};

