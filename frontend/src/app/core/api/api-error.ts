/**
 * The single error type the rest of the app sees for failed API calls. Created by the HTTP error
 * interceptor so components never deal with raw `HttpErrorResponse`s or server text.
 */
export class ApiError extends Error {
  constructor(
    /** HTTP status; 0 means the request never reached the server (offline, CORS, DNS). */
    readonly status: number,
    /** Safe, friendly text to show the reader. */
    readonly userMessage: string,
    /** Server trace id from the ProblemDetails body, for matching a report to the API logs. */
    readonly traceId?: string,
  ) {
    super(userMessage);
    this.name = 'ApiError';
  }
}
