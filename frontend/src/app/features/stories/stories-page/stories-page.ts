import {
  ChangeDetectionStrategy,
  Component,
  computed,
  ElementRef,
  inject,
  linkedSignal,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, debounceTime, filter, map, of, startWith, switchMap } from 'rxjs';
import { toUserMessage } from '../../../core/api/error-message';
import { StoriesApiService } from '../../../core/api/stories-api.service';
import { SKELETON_ROW_COUNT, STORY_QUERY_LIMITS, UI_TIMING } from '../../../core/constants/app.constants';
import { PagedResult, Story, StoryQuery } from '../../../core/models/story.model';
import { AuthorFilter } from '../author-filter/author-filter';
import { Paginator } from '../paginator/paginator';
import { SearchBox } from '../search-box/search-box';
import { EmptyState } from '../status-panels/empty-state';
import { ErrorState } from '../status-panels/error-state';
import { StoryList } from '../story-list/story-list';
import { parseStoryQuery, toQueryParams } from '../story-query';
import { StorySkeleton } from '../story-skeleton/story-skeleton';

type LoadState =
  | { status: 'loading' }
  | { status: 'success'; result: PagedResult<Story> }
  | { status: 'error'; message: string };

const sameQuery = (a: StoryQuery, b: StoryQuery) =>
  a.page === b.page && a.pageSize === b.pageSize && a.search === b.search && a.author === b.author;

/**
 * Container for the stories screen. The URL is the single source of truth for page state (ADR-010):
 * URL → query signal → request (switchMap cancels stale ones) → state signal → presentational children.
 * User actions only ever navigate; they never set data directly.
 */
@Component({
  selector: 'app-stories-page',
  imports: [AuthorFilter, EmptyState, ErrorState, Paginator, SearchBox, StoryList, StorySkeleton],
  templateUrl: './stories-page.html',
  styleUrl: './stories-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StoriesPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(StoriesApiService);

  private readonly resultsHeading = viewChild.required<ElementRef<HTMLElement>>('resultsHeading');

  protected readonly pageSizeOptions = STORY_QUERY_LIMITS.pageSizeOptions;
  protected readonly skeletonRows = SKELETON_ROW_COUNT;

  private readonly queryParams = toSignal(this.route.queryParamMap, { requireSync: true });

  protected readonly query = computed(() => parseStoryQuery(this.queryParams()), { equal: sameQuery });

  /** Text in the search box: follows the URL (e.g. back button) but runs ahead of it while debouncing. */
  protected readonly searchInput = linkedSignal(() => this.query().search);

  private readonly reloadCount = signal(0);

  protected readonly state = toSignal(
    toObservable(computed(() => ({ query: this.query(), reload: this.reloadCount() }))).pipe(
      switchMap(({ query }) =>
        this.api.getStories(query).pipe(
          map((result): LoadState => ({ status: 'success', result })),
          catchError((error: unknown) => of<LoadState>({ status: 'error', message: toUserMessage(error) })),
          startWith<LoadState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as LoadState },
  );

  /** Suggestions for the author filter; failure just means no suggestions. */
  protected readonly authors = toSignal(this.api.getAuthors().pipe(catchError(() => of<string[]>([]))), {
    initialValue: [],
  });

  protected readonly summary = computed(() => {
    const state = this.state();
    if (state.status === 'loading') {
      return 'Loading stories…';
    }
    if (state.status === 'error') {
      return '';
    }

    const { page, pageSize, totalCount, totalPages, items } = state.result;
    if (totalCount === 0) {
      return 'No stories found.';
    }
    if (items.length === 0) {
      return `Page ${page} is past the end. There are ${totalPages} pages.`;
    }

    const first = (page - 1) * pageSize + 1;
    const last = first + items.length - 1;
    const { search, author } = this.query();
    return (
      `Showing ${first}–${last} of ${totalCount} ${totalCount === 1 ? 'story' : 'stories'}` +
      (search ? ` matching “${search}”` : '') +
      (author ? ` by ${author}` : '')
    );
  });

  constructor() {
    toObservable(this.searchInput)
      .pipe(
        debounceTime(UI_TIMING.searchDebounceMs),
        map((term) => term.trim()),
        filter((term) => term !== this.query().search),
        takeUntilDestroyed(),
      )
      // replaceUrl: typing shouldn't add a history entry per pause.
      .subscribe((search) => this.navigate({ search, page: STORY_QUERY_LIMITS.defaultPage }, true));
  }

  protected onSearchInput(term: string): void {
    this.searchInput.set(term);
  }

  protected onAuthorSelected(author: string): void {
    this.navigate({ author, page: STORY_QUERY_LIMITS.defaultPage });
  }

  protected onAuthorCleared(): void {
    this.navigate({ author: '', page: STORY_QUERY_LIMITS.defaultPage });
  }

  protected onPageChange(page: number): void {
    this.navigate({ page }).then(() => this.focusResults());
  }

  protected onPageSizeChange(pageSize: number): void {
    this.navigate({ pageSize, page: STORY_QUERY_LIMITS.defaultPage });
  }

  protected clearCriteria(): void {
    this.searchInput.set('');
    this.navigate({ search: '', author: '', page: STORY_QUERY_LIMITS.defaultPage });
  }

  protected retry(): void {
    this.reloadCount.update((count) => count + 1);
  }

  private navigate(changes: Partial<StoryQuery>, replaceUrl = false): Promise<boolean> {
    return this.router.navigate([], {
      relativeTo: this.route,
      queryParams: toQueryParams({ ...this.query(), ...changes }),
      replaceUrl,
    });
  }

  /** After paging, move keyboard/screen-reader focus to the top of the new results. */
  private focusResults(): void {
    const heading = this.resultsHeading().nativeElement;
    heading.focus({ preventScroll: true });
    heading.scrollIntoView?.({ block: 'start', behavior: 'smooth' });
  }
}
