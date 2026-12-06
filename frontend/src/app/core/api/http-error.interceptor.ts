import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Logger } from '../logging/logger.service';
import { ApiError } from './api-error';
import { toUserMessage } from './error-message';

/**
 * Central HTTP error handling: logs every failed call once, with the server's trace id, and turns it
 * into an {@link ApiError} carrying a friendly message. Retrying stays a UI decision (the Retry button).
 */
export const httpErrorInterceptor: HttpInterceptorFn = (request, next) => {
  const logger = inject(Logger);

  return next(request).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse)) {
        return throwError(() => error);
      }

      const apiError = new ApiError(error.status, toUserMessage(error), readTraceId(error.error));
      logger.error('API request failed', {
        method: request.method,
        url: request.urlWithParams,
        status: error.status,
        traceId: apiError.traceId,
      });
      return throwError(() => apiError);
    }),
  );
};

/** ProblemDetails responses from the API include `traceId`; anything else has none. */
function readTraceId(body: unknown): string | undefined {
  if (typeof body === 'object' && body !== null && 'traceId' in body) {
    const { traceId } = body;
    return typeof traceId === 'string' ? traceId : undefined;
  }
  return undefined;
}
