import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { aPage, aStory } from '../../../../testing/story-fixtures';
import { API_BASE_URL } from '../../../core/api/api-base-url.token';
import { ERROR_MESSAGES } from '../../../core/constants/messages.constants';
import { PagedResult, Story } from '../../../core/models/story.model';
import { StoriesPage } from './stories-page';

describe('StoriesPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '', component: StoriesPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: '' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function open(url: string, authors: string[] = ['alice']) {
    harness = await RouterTestingHarness.create(url);
    http.expectOne('/api/stories/authors').flush(authors);
  }

  const storiesRequest = (): TestRequest => http.expectOne((r) => r.url === '/api/stories');
  const element = () => harness.routeNativeElement!;
  const text = (selector: string) => element().querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  const currentUrl = () => TestBed.inject(Router).url;
  const sleep = (ms: number) => new Promise((resolve) => setTimeout(resolve, ms));

  async function respond(request: TestRequest, page: PagedResult<Story>) {
    request.flush(page);
    await harness.fixture.whenStable();
  }

  it('reads the query from the URL and requests that page', async () => {
    await open('/?q=rust&author=pg&page=2&size=10');

    const request = storiesRequest();
    expect(request.request.params.get('search')).toBe('rust');
    expect(request.request.params.get('author')).toBe('pg');
    expect(request.request.params.get('page')).toBe('2');
    expect(request.request.params.get('pageSize')).toBe('10');
    await respond(request, aPage([aStory()], { page: 2, pageSize: 10, totalCount: 11 }));
  });

  it('shows skeleton rows while loading, then the stories with a summary', async () => {
    await open('/');
    expect(element().querySelector('app-story-skeleton')).not.toBeNull();
    expect(text('[role="status"]')).toBe('Loading stories…');

    await respond(storiesRequest(), aPage([aStory({ id: 1 }), aStory({ id: 2 })], { totalCount: 45 }));

    expect(element().querySelector('app-story-skeleton')).toBeNull();
    expect(element().querySelectorAll('app-story-row').length).toBe(2);
    expect(text('[role="status"]')).toBe('Showing 1–2 of 45 stories');
  });

  it('numbers stories by their overall rank on later pages', async () => {
    await open('/?page=3&size=10');

    await respond(storiesRequest(), aPage([aStory()], { page: 3, pageSize: 10, totalCount: 21 }));

    expect(text('.story__rank')).toBe('21');
    expect(text('[role="status"]')).toBe('Showing 21–21 of 21 stories');
  });

  it('debounces typing, then writes q to the URL and resets to page 1', async () => {
    await open('/?page=3');
    await respond(storiesRequest(), aPage([aStory()], { page: 3, totalCount: 60 }));

    const input = element().querySelector<HTMLInputElement>('#story-search')!;
    for (const value of ['r', 'ru', 'rust']) {
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }

    await sleep(150);
    expect(currentUrl()).toBe('/?page=3'); // still debouncing
    http.expectNone((r) => r.url === '/api/stories');

    await sleep(300);
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/?q=rust');
    const request = storiesRequest();
    expect(request.request.params.get('search')).toBe('rust');
    expect(request.request.params.get('page')).toBe('1');
    await respond(request, aPage([]));
  });

  it('paging updates the URL and requests the new page', async () => {
    await open('/');
    await respond(storiesRequest(), aPage([aStory()], { totalCount: 60 }));

    element().querySelector<HTMLButtonElement>('[aria-label="Page 2"]')!.click();
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/?page=2');
    await respond(storiesRequest(), aPage([aStory({ id: 21 })], { page: 2, totalCount: 60 }));
    expect(element().querySelector('[aria-current="page"]')?.textContent?.trim()).toBe('2');
  });

  it('moves focus to the results heading after paging', async () => {
    await open('/');
    await respond(storiesRequest(), aPage([aStory()], { totalCount: 60 }));

    element().querySelector<HTMLButtonElement>('[aria-label="Page 2"]')!.click();
    await harness.fixture.whenStable();
    await respond(storiesRequest(), aPage([aStory()], { page: 2, totalCount: 60 }));

    expect(document.activeElement?.textContent).toContain('Newest stories');
  });

  it('changing page size resets to page 1', async () => {
    await open('/?page=2');
    await respond(storiesRequest(), aPage([aStory()], { page: 2, totalCount: 60 }));

    const select = element().querySelector('select')!;
    select.value = '50';
    select.dispatchEvent(new Event('change'));
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/?size=50');
    await respond(storiesRequest(), aPage([], { totalCount: 0 }));
  });

  it('clicking an author applies the author filter', async () => {
    await open('/?page=2');
    await respond(storiesRequest(), aPage([aStory({ author: 'dang' })], { page: 2, totalCount: 30 }));

    element().querySelector<HTMLButtonElement>('.story__author')!.click();
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/?author=dang');
    await respond(storiesRequest(), aPage([aStory({ author: 'dang' })]));
    expect(text('.chip')).toContain('dang');
  });

  it('shows an empty state that can clear the criteria', async () => {
    await open('/?q=zzz&author=nobody');
    await respond(storiesRequest(), aPage([], { totalCount: 0 }));

    expect(text('app-empty-state')).toContain('No stories found');
    element().querySelector<HTMLButtonElement>('app-empty-state button')!.click();
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/');
    await respond(storiesRequest(), aPage([aStory()]));
  });

  it('offers a way back when the page is past the end', async () => {
    await open('/?page=9');
    await respond(storiesRequest(), aPage([], { page: 9, totalCount: 45 }));

    expect(text('[role="status"]')).toBe('Page 9 is past the end. There are 3 pages.');
    element().querySelector<HTMLButtonElement>('.out-of-range__action')!.click();
    await harness.fixture.whenStable();

    expect(currentUrl()).toBe('/?page=3');
    await respond(storiesRequest(), aPage([aStory()], { page: 3, totalCount: 45 }));
  });

  it('shows a friendly error and retries on demand', async () => {
    await open('/');
    storiesRequest().flush(null, { status: 503, statusText: 'Service Unavailable' });
    await harness.fixture.whenStable();

    expect(text('[role="alert"]')).toContain(ERROR_MESSAGES.unavailable);

    element().querySelector<HTMLButtonElement>('app-error-state button')!.click();
    await harness.fixture.whenStable();

    await respond(storiesRequest(), aPage([aStory()]));
    expect(element().querySelector('[role="alert"]')).toBeNull();
    expect(element().querySelectorAll('app-story-row').length).toBe(1);
  });

  it('still works when author suggestions fail to load', async () => {
    harness = await RouterTestingHarness.create('/');
    http.expectOne('/api/stories/authors').flush(null, { status: 500, statusText: 'Error' });

    await respond(storiesRequest(), aPage([aStory()]));

    expect(element().querySelectorAll('app-story-row').length).toBe(1);
  });

  it('follows browser back/forward by re-reading the URL', async () => {
    await open('/?q=go');
    await respond(storiesRequest(), aPage([aStory()]));

    await harness.navigateByUrl('/?q=rust');
    const request = storiesRequest();

    expect(request.request.params.get('search')).toBe('rust');
    expect(element().querySelector<HTMLInputElement>('#story-search')!.value).toBe('rust');
    await respond(request, aPage([aStory()]));
  });
});
