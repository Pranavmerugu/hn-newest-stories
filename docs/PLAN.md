# Phase 1: Implementation Plan

This plan builds on the decisions in [ARCHITECTURE.md](ARCHITECTURE.md).

**Status: approved with these changes:**
- Angular 21 (LTS).
- Find by title, filter by author (ADR-014).
- Full Azure deployment.

Every other open point in section 6 uses the recommended default.

> **Later change (Phase 2 review):** the author filter, the `/api/stories/authors` endpoint and the
> author on each row were removed. Search now matches titles that contain every typed word, whole
> or partial. The author-related rows below are kept as the original plan; see the revised ADR-014.

---

## 1. Repository layout

```
hn-newest-stories/
├─ .github/workflows/
│  ├─ ci.yml                    build + test both apps on every PR / push
│  ├─ deploy-api.yml            App Service deploy on main (OIDC)
│  └─ deploy-web.yml            Static Web Apps deploy on main
├─ backend/
│  ├─ global.json               pins SDK roll-forward; TFM is net10.0
│  ├─ Directory.Build.props     nullable, implicit usings, warnings-as-errors, analyzers
│  ├─ Directory.Packages.props  central package versions
│  ├─ HackerNews.slnx
│  ├─ src/
│  │  ├─ HackerNews.Domain/
│  │  ├─ HackerNews.Application/
│  │  ├─ HackerNews.Infrastructure/
│  │  └─ HackerNews.Api/
│  └─ tests/
│     ├─ HackerNews.Domain.Tests/
│     ├─ HackerNews.Application.Tests/
│     ├─ HackerNews.Infrastructure.Tests/
│     └─ HackerNews.Api.IntegrationTests/
├─ frontend/                     Angular workspace (hn-reader)
├─ docs/  ARCHITECTURE.md · PLAN.md · AI-LOG.md
├─ .editorconfig · .gitignore
└─ README.md                     written in the final phase
```

---

## 2. Backend design

### 2.1 Domain (no dependencies)

| Type | Responsibility |
|------|----------------|
| `Story` (sealed record) | Holds `Id`, `Title`, `Url?`, `Author`, `Score`, `CommentCount`, `PublishedAt`. Derived properties: `HasExternalLink`, `Domain` (host with `www.` stripped), `DiscussionUrl` (`https://news.ycombinator.com/item?id={Id}`). |
| `Story.Create(...)` | Factory that enforces the invariants: title is trimmed and not blank. A URL that isn't absolute http(s) is treated as missing (see the edge cases below). |

### 2.2 Application

| Type | Responsibility |
|------|----------------|
| `IQueryHandler<TQuery,TResult>` | The small dispatch abstraction from ADR-008. |
| `GetNewestStoriesQuery(int Page, int PageSize, string? Search, string? Author)` | The use-case input. |
| `GetNewestStoriesHandler` | Loads the snapshot from `INewestStoriesSource`. Applies the **find** (`Search`, trimmed, case-insensitive `Contains` on the title) AND the **filter** (`Author`, trimmed, case-insensitive exact match). Then pages and maps to `StoryDto`. |
| `GetAuthorsQuery` / `GetAuthorsHandler` | Returns the distinct authors in the snapshot, sorted case-insensitively. Supplies the filter suggestions. |
| `INewestStoriesSource` | Port with one method, `Task<IReadOnlyList<Story>> GetNewestAsync(CancellationToken)`. Returns stories newest-first, already filtered. |
| `PagedResult<T>` | `Items, Page, PageSize, TotalCount, TotalPages`, built by a static `Create(...)` so the paging maths lives in one place. |
| `StoryDto` | The API response shape (ADR-006). |
| `AddApplication()` | DI registration extension. |

### 2.3 Infrastructure

| Type | Responsibility |
|------|----------------|
| `HackerNewsOptions` | `BaseUrl`, `MaxStories` (200), `MaxDegreeOfParallelism` (10), `IdsCacheDuration` (60 s), `ItemCacheDuration` (10 min), plus the resilience settings. Validated with DataAnnotations and `ValidateOnStart()`. |
| `HnItem` (record) | The raw HN JSON shape: `id, type, by, time` (unix seconds), `title, url, score, descendants, deleted, dead`. |
| `IHackerNewsApiClient` / `HackerNewsApiClient` | Typed `HttpClient` with just two calls, `GetNewStoryIdsAsync` and `GetItemAsync(id)`. No business logic. |
| `CachingHackerNewsApiClient` | **Decorator** that wraps both calls in `HybridCache.GetOrCreateAsync`. Keys are `hn:newstories` and `hn:item:{id}`, each with its own TTL. |
| `NewestStoriesSource : INewestStoriesSource` | Takes the first `MaxStories` IDs and runs `Parallel.ForEachAsync` with bounded parallelism. Maps `HnItem` → `Story` and skips anything that can't be shown. Per-item failures are caught and logged. Results are put back in ID order. |
| `HackerNewsResilience` | The custom Polly v8 pipeline from ADR-005: total timeout → retry → circuit breaker → attempt timeout. |
| `HackerNewsUnavailableException` | Thrown when the ID list can't be fetched. |
| `AddInfrastructure(IConfiguration)` | Registers all of the above. |

**DI lifetime decision:** typed `HttpClient`s are transient, so `CachingHackerNewsApiClient` and
`NewestStoriesSource` are registered as **transient/scoped, never singleton**. A singleton would
hold on to one `HttpClient` and its handler forever, which defeats `IHttpClientFactory`'s handler
rotation (stale DNS). `HybridCache` itself is a singleton.

### 2.4 Api (composition root)

- Minimal API: `MapGroup("/api/stories").MapGet("/", ...)`. The query parameters bind to a
  `[AsParameters]` record.
- **Validation:** uses .NET 10's built-in minimal-API validation (`builder.Services.AddValidation()`)
  with DataAnnotations on that record. Bad input returns **400 ValidationProblemDetails**
  automatically.
  - `page`: 1 to 10,000, default 1.
  - `pageSize`: 1 to 50, default 20.
  - `search`: at most 100 characters, optional.
  - `author`: at most 15 characters, optional.
- **Error handling:** `AddProblemDetails()` plus an `IExceptionHandler`.
  - `HackerNewsUnavailableException` → **503** with a `Retry-After` header.
  - Anything else → **500**, with no stack trace outside Development.
- **CORS:** a named policy reading `Cors:AllowedOrigins`. In dev the Angular proxy means CORS
  isn't needed; in prod it allows the Static Web Apps origin.
- **Also:** `MapOpenApi()` in Development, `MapHealthChecks("/health")`, `public partial class Program`
  (needed for `WebApplicationFactory`), and response compression.

### 2.5 Endpoints

| Method | Route | Responses |
|--------|-------|-----------|
| GET | `/api/stories?page=&pageSize=&search=&author=` | 200 `PagedResult<StoryDto>` · 400 · 503 · 500 |
| GET | `/api/stories/authors` | 200 `string[]` · 503 |
| GET | `/health` | 200 / 503 |
| GET | `/openapi/v1.json` | Development only |

---

## 3. Frontend design (Angular 21 LTS, standalone, zoneless, signals)

```
frontend/src/app/
├─ app.config.ts / app.routes.ts      '' → StoriesPage, '**' → redirect ''
├─ core/
│  ├─ api/stories-api.service.ts      HttpClient → PagedResult<Story>
│  ├─ api/api-config.ts               API_BASE_URL InjectionToken (from environment)
│  ├─ models/story.ts                 Story, PagedResult interfaces (mirror DTOs)
│  └─ theme/theme.service.ts          light/dark/system signal, localStorage, <html data-theme>
├─ shared/
│  ├─ relative-time.pipe.ts           Intl.RelativeTimeFormat ("3 hours ago")
│  └─ pluralize helper                "1 comment" / "57 comments"
└─ features/stories/
   ├─ stories-page/                   container: URL ⇄ signals, loading/error/data state
   ├─ search-box/                     "Find in titles": labelled input, clear button, emits raw term
   ├─ author-filter/                  "Filter by author": input + <datalist> suggestions,
   │                                  applies on select/Enter, active filter shown as removable chip
   ├─ story-list/                     <ol start=rank> of rows, aria-live result count
   ├─ story-row/                      title link | "Discussion" badge, domain, metadata line;
   │                                  author name is a button that applies the author filter
   ├─ story-skeleton/                 shimmer rows (reduced-motion aware)
   ├─ paginator/                      <nav aria-label="Pagination">, prev/next, numbered
   │                                  pages with ellipsis, page-size select (10/20/30/50)
   ├─ empty-state/                    "No stories match 'x'", plus a "Clear search" button
   └─ error-state/                    friendly message + Retry button
```

**How state flows through StoriesPage (ADR-010):**
1. `queryParamMap` is read into signals with `toSignal`, then normalised:
   - A bad `page` becomes 1.
   - A `size` outside the allowed list becomes 20.
2. Typing in the search box updates a local `searchInput` signal. That signal is debounced
   (300 ms) and then written to the URL as `q`, with `page` reset to 1 and `replaceUrl` so history
   isn't flooded.
   Setting or clearing the author filter writes `author` to the URL and resets `page` to 1,
   with no debounce because it's a single discrete action.
3. URL params → `toObservable` → `switchMap(api.get)` → a `state` signal of
   `{ status: 'loading' | 'success' | 'error', data?, error? }`. `switchMap` cancels stale
   requests.
4. When the page changes, the view scrolls to the top and focus moves to the list heading, so
   keyboard and screen-reader users land in the right place.
5. If `page > totalPages` (e.g. an old link), the page shows a "page doesn't exist" message with a
   "Go to last page" link.

**Styling:**
- Plain SCSS with CSS custom properties for the theme tokens. No UI library.
- Self-hosted variable fonts via `@fontsource-variable` packages: **Source Serif 4** for headlines
  and **Inter** for metadata. No call to the Google Fonts CDN.

**Deployment config:**
- `staticwebapp.config.json` sets up the SPA fallback (any route → `index.html`).
- `environment.production.ts` holds the API URL.
- `proxy.conf.json` serves `/api` from localhost in development.

---

## 4. Test plan

### 4.1 Required edge cases and where each is tested

| Edge case | Layer | Test(s) |
|-----------|-------|---------|
| **Missing URL** (Ask HN) | Domain, Infra, API, FE | `Story.HasExternalLink` is false and `DiscussionUrl` is set. The source keeps the story. The JSON has `url: null`. The row renders a discussion link with a "Discussion" badge. |
| **Malformed URL** (`javascript:`, relative) | Domain | Treated as missing, so we never render unsafe hrefs. |
| **Deleted / dead items** | Infra | `deleted:true` and `dead:true` are skipped. |
| **Null item** (HN returns `null`) | Infra | Skipped, and the null is cached (no refetch on the next call). |
| **Null / blank title** | Domain, Infra | `Story.Create` rejects it, so the source skips it. |
| **Non-story types** (job, poll) | Infra | Skipped. |
| **Empty search results** | App, API, FE | `TotalCount = 0`, `TotalPages = 0`, empty items. API returns 200. The empty state shows with a "Clear search" button. |
| **Find normalisation** | App | Case-insensitive contains on the title only (an author name in `search` does *not* match). Whitespace-only search means no filter. |
| **Author filter** | App, API, FE | Case-insensitive exact match ("PG" matches "pg", "p" does not). Combines with find using AND. An unknown author gives an empty result. Clicking an author on a row sets the filter, and the chip clears it. |
| **Authors list** | App, API | Distinct, sorted case-insensitively, and empty when there are no stories. |
| **Last partial page** | App, API, FE | 45 items with size 20: page 3 has 5 items, and `TotalPages` is 3. The "Next" button is disabled on the last page. |
| **Out-of-range page (high)** | App, API, FE | Page 99 returns 200 with empty items and the correct totals. The FE offers "Go to last page". |
| **Out-of-range page (≤ 0) / bad size** | API, FE | `page=0`, `pageSize=0`, `pageSize=51` and `page=abc` all return 400 ValidationProblemDetails. The FE turns bad URL params into defaults. |
| **HN API timeout** | Infra, API | Attempt timeout → retried → succeeds. The total timeout is exceeded → the item is skipped. The ID list times out with an empty cache → 503 ProblemDetails. |
| **Cache expiry** | Infra, API | Unit: the decorator passes the configured TTLs to HybridCache (a substitute for the abstract class). Integration: a short TTL is configured, a second call within the TTL doesn't hit the stub, and after the TTL the ID list is refetched while unchanged items stay cached. |

### 4.2 Additional backend tests

- **Stampede:** 20 concurrent `GetNewestAsync` calls on a cold cache cause exactly **one** ID-list
  fetch and one fetch per item.
- **Failures aren't cached:** an item fetch that throws is retried on the next request.
- **Order and cap:** results keep newest-first order despite parallel completion, and at most
  `MaxStories` are returned.
- **Resilience:**
  - A 503 then a 200 means it retries and succeeds.
  - A 404 isn't retried.
  - Repeated failures open the circuit breaker.
- **Partial failure:** 1 of 5 items throws, so 4 are returned and a warning is logged.
- **Cancellation:** a cancelled request token cancels the work and isn't logged as an item failure.
- **Options validation:** an invalid config makes startup fail fast.
- **Integration:**
  - The response JSON shape matches the contract (camelCase, ISO dates).
  - CORS headers are sent for an allowed origin and not for others.
  - `/health` returns 200.
  - The 500 response has no stack trace outside Development.

### 4.3 Frontend tests (Vitest + TestBed)

- **StoriesApiService:** builds the right query params, omits an empty search, and passes errors
  through (`HttpTestingController`).
- **StoriesPage:**
  - The URL drives the request.
  - The search debounce (fake timers) writes `q` and resets `page` to 1.
  - Changing page or size updates the URL.
  - Shows loading → success, then error → Retry.
  - Shows the empty state, and the out-of-range page notice.
  - Routing is checked with `RouterTestingHarness`, including back/forward.
- **StoryRow:**
  - External link: `href`, `target="_blank"`, `rel="noopener noreferrer"`, and the domain is shown.
  - No-URL story: discussion link with the badge.
  - Metadata pluralisation.
- **Paginator:**
  - Prev is disabled on page 1 and Next on the last page.
  - `aria-current="page"`, ellipsis windowing, keyboard activation (Enter/Space on real buttons).
  - Emits page changes and page-size changes.
- **SearchBox:** label association, clear button, emits on input.
- **ThemeService:** follows the system theme by default, a toggle overrides it, and the choice is
  saved.
- **RelativeTimePipe:** seconds, minutes, hours and days.

---

## 5. Phase 2 increments

Each step ends with a build and tests run, and the output is shown before moving on.

| # | Increment | Done when |
|---|-----------|-----------|
| 1 | `git init`, solution scaffold, central packages, editorconfig | `dotnet build` passes, empty test run passes |
| 2 | Domain (`Story`) + tests | Domain tests green |
| 3 | Application (query, handler, `PagedResult`) + tests | App tests green |
| 4 | Infrastructure: typed client + Polly pipeline + tests | Infra client/resilience tests green |
| 5 | Infrastructure: caching decorator + `NewestStoriesSource` + tests | Stampede, expiry and partial-failure tests green |
| 6 | Api: endpoint, validation, exception handler, CORS, health + integration tests | All .NET tests green, manual `curl` against the live HN API |
| 7 | Angular scaffold (v21 LTS, Vitest, zoneless), core service, models, theme + tests | `ng build` and `ng test` green |
| 8 | Feature components + tests | All FE tests green |
| 9 | Visual polish: typography, dark mode, skeletons, a11y pass | Manual check in the browser, contrast verified |
| 10 | GitHub Actions CI + deploy workflows, SWA config, Azure provisioning (resource group, App Service plan + Linux web app, Static Web App, OIDC federated credential) | CI green on GitHub, both apps live, smoke-tested over HTTPS |
| 11 | README (Mermaid diagram, run/test/deploy, Working with AI) + interview review list | Done |

---

## 6. Resolved decisions

1. **Angular version:** **21.2.x LTS**, as the developer chose (ADR-015).
2. **Search fields:** find by **title**, filter by **author**, as the developer chose (ADR-014).
3. **Validation location:** .NET 10 built-in minimal-API validation at the Api edge (default).
4. **Fonts:** self-hosted Source Serif 4 and Inter (default).
5. **Page sizes:** 10 / 20 / 30 / 50, default 20 (default).
6. **Azure:** full deployment. The developer supplies the Azure and GitHub details. The Azure CLI
   (`az`) and GitHub CLI (`gh`) are needed at increment 10.
