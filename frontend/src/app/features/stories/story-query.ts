import { ParamMap, Params } from '@angular/router';
import { STORY_QUERY_LIMITS, URL_PARAMS } from '../../core/constants/app.constants';
import { StoryQuery } from '../../core/models/story.model';

export const DEFAULT_STORY_QUERY: StoryQuery = {
  page: STORY_QUERY_LIMITS.defaultPage,
  pageSize: STORY_QUERY_LIMITS.defaultPageSize,
  search: '',
  author: '',
};

/**
 * Reads the page state from the URL. Hand-edited or stale URLs are normalised to valid values
 * instead of producing a 400 from the API.
 */
export function parseStoryQuery(params: ParamMap): StoryQuery {
  const pageSize = toInt(params.get(URL_PARAMS.pageSize));

  return {
    page: Math.max(STORY_QUERY_LIMITS.defaultPage, toInt(params.get(URL_PARAMS.page)) ?? STORY_QUERY_LIMITS.defaultPage),
    pageSize: isAllowedPageSize(pageSize) ? pageSize : STORY_QUERY_LIMITS.defaultPageSize,
    search: (params.get(URL_PARAMS.search) ?? '').trim().slice(0, STORY_QUERY_LIMITS.maxSearchLength),
    author: (params.get(URL_PARAMS.author) ?? '').trim().slice(0, STORY_QUERY_LIMITS.maxAuthorLength),
  };
}

/** Writes the page state back to the URL, omitting defaults so links stay short and canonical. */
export function toQueryParams(query: StoryQuery): Params {
  return {
    [URL_PARAMS.search]: query.search || null,
    [URL_PARAMS.author]: query.author || null,
    [URL_PARAMS.page]: query.page === DEFAULT_STORY_QUERY.page ? null : query.page,
    [URL_PARAMS.pageSize]: query.pageSize === DEFAULT_STORY_QUERY.pageSize ? null : query.pageSize,
  };
}

function toInt(value: string | null): number | null {
  if (value === null || !/^\d+$/.test(value)) {
    return null;
  }
  return Number(value);
}

function isAllowedPageSize(value: number | null): value is number {
  return value !== null && (STORY_QUERY_LIMITS.pageSizeOptions as readonly number[]).includes(value);
}
