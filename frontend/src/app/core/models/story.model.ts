/** A story as returned by GET /api/stories (mirrors the backend StoryDto). */
export interface Story {
  id: number;
  title: string;
  /** External article link; null for text posts such as Ask HN. */
  url: string | null;
  /** Host of `url` without "www."; null when there is no link. */
  domain: string | null;
  /** Hacker News discussion page; always present. */
  hnUrl: string;
  author: string;
  score: number;
  commentCount: number;
  /** ISO-8601 timestamp. */
  publishedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** What the user asked for: page, page size, title search ("find") and author ("filter"). */
export interface StoryQuery {
  page: number;
  pageSize: number;
  search: string;
  author: string;
}
