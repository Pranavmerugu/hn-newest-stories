/** API routes, relative to the configured API base URL. */
export const API_ROUTES = {
  stories: '/api/stories',
  authors: '/api/stories/authors',
} as const;

/** Mirrors the backend's StoryQueryLimits so client and server agree on bounds. */
export const STORY_QUERY_LIMITS = {
  defaultPage: 1,
  defaultPageSize: 20,
  pageSizeOptions: [10, 20, 30, 50],
  maxSearchLength: 100,
  maxAuthorLength: 15,
} as const;

/** Names of the query-string parameters that hold the page state in the browser URL. */
export const URL_PARAMS = {
  search: 'q',
  author: 'author',
  page: 'page',
  pageSize: 'size',
} as const;

export const UI_TIMING = {
  searchDebounceMs: 300,
} as const;

export const PAGINATION = {
  /** Page buttons shown on each side of the current page before collapsing into an ellipsis. */
  siblingCount: 1,
} as const;

export const STORAGE_KEYS = {
  theme: 'hn-reader.theme',
} as const;

export const SKELETON_ROW_COUNT = 8;
