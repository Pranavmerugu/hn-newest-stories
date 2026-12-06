import { convertToParamMap } from '@angular/router';
import { DEFAULT_STORY_QUERY, parseStoryQuery, toQueryParams } from './story-query';

describe('parseStoryQuery', () => {
  it('returns defaults for an empty URL', () => {
    expect(parseStoryQuery(convertToParamMap({}))).toEqual(DEFAULT_STORY_QUERY);
  });

  it('reads all parameters', () => {
    const query = parseStoryQuery(convertToParamMap({ q: 'rust', author: 'pg', page: '3', size: '50' }));

    expect(query).toEqual({ search: 'rust', author: 'pg', page: 3, pageSize: 50 });
  });

  it.each(['0', '-2', 'abc', '1.5', ''])('normalises invalid page "%s" to 1', (page) => {
    expect(parseStoryQuery(convertToParamMap({ page })).page).toBe(1);
  });

  it.each(['7', '0', '500', 'x'])('normalises page size "%s" that is not an option to the default', (size) => {
    expect(parseStoryQuery(convertToParamMap({ size })).pageSize).toBe(20);
  });

  it('trims and caps search and author to the API limits', () => {
    const query = parseStoryQuery(convertToParamMap({ q: `  ${'a'.repeat(150)}  `, author: ' averyveryverylongname ' }));

    expect(query.search).toHaveLength(100);
    expect(query.author).toBe('averyveryverylo');
  });
});

describe('toQueryParams', () => {
  it('omits default values so URLs stay short', () => {
    expect(toQueryParams(DEFAULT_STORY_QUERY)).toEqual({ q: null, author: null, page: null, size: null });
  });

  it('writes non-default values', () => {
    expect(toQueryParams({ search: 'go', author: 'dang', page: 2, pageSize: 50 })).toEqual({
      q: 'go',
      author: 'dang',
      page: 2,
      size: 50,
    });
  });

  it('round-trips through parseStoryQuery', () => {
    const original = { search: 'rust', author: 'pg', page: 4, pageSize: 10 };
    const params = Object.fromEntries(
      Object.entries(toQueryParams(original)).filter(([, v]) => v !== null).map(([k, v]) => [k, String(v)]),
    );

    expect(parseStoryQuery(convertToParamMap(params))).toEqual(original);
  });
});
