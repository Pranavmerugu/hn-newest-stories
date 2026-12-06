import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { ERROR_MESSAGES } from '../constants/messages.constants';

/** Translates an HTTP failure into a message a reader can act on; never shows raw server output. */
export function toUserMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) {
    return ERROR_MESSAGES.unexpected;
  }

  switch (error.status) {
    case 0:
      return ERROR_MESSAGES.network;
    case HttpStatusCode.ServiceUnavailable:
      return ERROR_MESSAGES.unavailable;
    case HttpStatusCode.BadRequest:
      return ERROR_MESSAGES.invalidRequest;
    default:
      return ERROR_MESSAGES.unexpected;
  }
}
