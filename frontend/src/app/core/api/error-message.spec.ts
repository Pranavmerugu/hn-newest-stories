import { HttpErrorResponse } from '@angular/common/http';
import { ERROR_MESSAGES } from '../constants/messages.constants';
import { ApiError } from './api-error';
import { toUserMessage } from './error-message';

describe('toUserMessage', () => {
  it.each([
    [0, ERROR_MESSAGES.network],
    [503, ERROR_MESSAGES.unavailable],
    [429, ERROR_MESSAGES.tooManyRequests],
    [400, ERROR_MESSAGES.invalidRequest],
    [500, ERROR_MESSAGES.unexpected],
    [404, ERROR_MESSAGES.unexpected],
  ])('maps HTTP %i to a friendly message', (status, expected) => {
    expect(toUserMessage(new HttpErrorResponse({ status }))).toBe(expected);
  });

  it('passes through the message of an ApiError from the interceptor', () => {
    expect(toUserMessage(new ApiError(503, 'custom'))).toBe('custom');
  });

  it('handles non-HTTP errors', () => {
    expect(toUserMessage(new Error('boom'))).toBe(ERROR_MESSAGES.unexpected);
  });
});
