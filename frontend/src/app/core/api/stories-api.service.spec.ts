import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PagedResult, Story } from '../models/story.model';
import { API_BASE_URL } from './api-base-url.token';
import { StoriesApiService } from './stories-api.service';

describe('StoriesApiService', () => {
  let service: StoriesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: 'https://api.test' },
      ],
    });
    service = TestBed.inject(StoriesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests a page with paging parameters only when no criteria are set', () => {
    service.getStories({ page: 2, pageSize: 20, search: '', author: '' }).subscribe();

    const request = http.expectOne((r) => r.url === 'https://api.test/api/stories');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.keys()).toEqual(['page', 'pageSize']);
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('20');
    request.flush(emptyPage());
  });

  it('sends search and author when present', () => {
    service.getStories({ page: 1, pageSize: 10, search: 'rust', author: 'pg' }).subscribe();

    const request = http.expectOne((r) => r.url === 'https://api.test/api/stories');
    expect(request.request.params.get('search')).toBe('rust');
    expect(request.request.params.get('author')).toBe('pg');
    request.flush(emptyPage());
  });

  it('returns the paged result from the response body', () => {
    const page: PagedResult<Story> = { ...emptyPage(), totalCount: 1, totalPages: 1 };
    let result: PagedResult<Story> | undefined;

    service.getStories({ page: 1, pageSize: 20, search: '', author: '' }).subscribe((r) => (result = r));
    http.expectOne(() => true).flush(page);

    expect(result).toEqual(page);
  });

  it('propagates HTTP errors to the caller', () => {
    let status: number | undefined;

    service.getStories({ page: 1, pageSize: 20, search: '', author: '' }).subscribe({ error: (e) => (status = e.status) });
    http.expectOne(() => true).flush(null, { status: 503, statusText: 'Service Unavailable' });

    expect(status).toBe(503);
  });

  it('loads authors from the authors endpoint', () => {
    let authors: string[] | undefined;

    service.getAuthors().subscribe((a) => (authors = a));
    http.expectOne('https://api.test/api/stories/authors').flush(['alice', 'bob']);

    expect(authors).toEqual(['alice', 'bob']);
  });
});

function emptyPage(): PagedResult<Story> {
  return { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
}
