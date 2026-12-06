import { HttpErrorResponse } from '@angular/common/http';
import { ERROR_MESSAGES } from '../constants/messages.constants';
import { toUserMessage } from './error-message';

describe('toUserMessage', () => {
  it.each([
    [0, ERROR_MESSAGES.network],
    [503, ERROR_MESSAGES.unavailable],
    [400, ERROR_MESSAGES.invalidRequest],
    [500, ERROR_MESSAGES.unexpected],
    [404, ERROR_MESSAGES.unexpected],
  ])('maps HTTP %i to a friendly message', (status, expected) => {
    expect(toUserMessage(new HttpErrorResponse({ status }))).toBe(expected);
  });

  it('handles non-HTTP errors', () => {
    expect(toUserMessage(new Error('boom'))).toBe(ERROR_MESSAGES.unexpected);
  });
});
