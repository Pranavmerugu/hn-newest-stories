import { PagedResult, Story } from '../app/core/models/story.model';

export function aStory(overrides: Partial<Story> = {}): Story {
  const id = overrides.id ?? 1;
  return {
    id,
    title: `Story ${id}`,
    url: `https://example.com/${id}`,
    domain: 'example.com',
    hnUrl: `https://news.ycombinator.com/item?id=${id}`,
    author: 'alice',
    ...overrides,
  };
}

export function aPage(items: Story[], overrides: Partial<PagedResult<Story>> = {}): PagedResult<Story> {
  const pageSize = overrides.pageSize ?? 20;
  const totalCount = overrides.totalCount ?? items.length;
  return {
    items,
    page: 1,
    pageSize,
    totalCount,
    totalPages: Math.ceil(totalCount / pageSize),
    ...overrides,
  };
}
