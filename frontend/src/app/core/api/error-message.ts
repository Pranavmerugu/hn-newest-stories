import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { ERROR_MESSAGES } from '../constants/messages.constants';
import { ApiError } from './api-error';

/** Translates a failure into a message a reader can act on; never shows raw server output. */
export function toUserMessage(error: unknown): string {
  if (error instanceof ApiError) {
    return error.userMessage;
  }
  if (!(error instanceof HttpErrorResponse)) {
    return ERROR_MESSAGES.unexpected;
  }

  switch (error.status) {
    case 0:
      return ERROR_MESSAGES.network;
    case HttpStatusCode.ServiceUnavailable:
      return ERROR_MESSAGES.unavailable;
    case HttpStatusCode.TooManyRequests:
      return ERROR_MESSAGES.tooManyRequests;
    case HttpStatusCode.BadRequest:
      return ERROR_MESSAGES.invalidRequest;
    default:
      return ERROR_MESSAGES.unexpected;
  }
}
