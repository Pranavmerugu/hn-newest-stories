/** User-facing text for error states; kept together so wording stays consistent. */
export const ERROR_MESSAGES = {
  network: "We couldn't reach the server. Check your connection and try again.",
  unavailable: 'Hacker News is temporarily unavailable. Please try again in a moment.',
  invalidRequest: 'That request looks invalid. Try clearing your search or filters.',
  unexpected: 'Something went wrong while loading stories.',
} as const;
