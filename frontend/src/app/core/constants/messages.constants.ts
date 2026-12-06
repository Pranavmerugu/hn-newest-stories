/** User-facing text for error states; kept together so wording stays consistent. */
export const ERROR_MESSAGES = {
  network: "We couldn't reach the server. Check your connection and try again.",
  unavailable: 'Hacker News is temporarily unavailable. Please try again in a moment.',
  tooManyRequests: "You're going a little fast. Please wait a moment and try again.",
  invalidRequest: 'That request looks invalid. Try clearing your search.',
  unexpected: 'Something went wrong while loading stories.',
} as const;
