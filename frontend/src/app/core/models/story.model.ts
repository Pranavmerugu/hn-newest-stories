/**
 * A story as displayed. The API returns more fields (score, comment count, publish time);
 * only what the UI uses is declared here.
 */
export interface Story {
  id: number;
  title: string;
  /** External article link; null for text posts such as Ask HN. */
  url: string | null;
  /** Host of `url` without "www."; null when there is no link. */
  domain: string | null;
  /** Hacker News discussion page; always present, used when there is no `url`. */
  hnUrl: string;
  author: string;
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
