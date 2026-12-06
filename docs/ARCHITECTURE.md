# Architecture Decision Records

Hacker News "Newest Stories" reader: an Angular front end backed by an ASP.NET Core Web API.

Each record lists the **Decision**, the **Alternatives considered**, and the **Reason**.
Where the developer picked something other than the AI's recommendation, the record says so and
leaves room for the developer's own rationale.

| # | Topic | Decision |
|---|-------|----------|
| 001 | Search & paging location | Server-side |
| 002 | Cache technology & stampede protection | HybridCache |
| 003 | Cache expiry strategy | Split TTL (IDs ~60 s, items ~10 min) |
| 004 | Fetching item details | Bounded parallelism, partial results |
| 005 | HTTP resilience | Custom Polly v8 pipeline |
| 006 | API contract & errors | Paged envelope + ProblemDetails |
| 007 | Solution layout | Clean Architecture (Domain / Application / Infrastructure / Api) |
| 008 | Use-case dispatch | Hand-rolled query handlers (no MediatR) |
| 009 | Target framework | .NET 10 (LTS) |
| 010 | Front-end state | Signals + URL-synced query params |
| 011 | UI direction | Editorial/typographic, dense list, light/dark, WCAG 2.1 AA |
| 012 | Test tooling | xUnit v3 + NSubstitute + AwesomeAssertions; Vitest; no E2E |
| 013 | Deployment & CI | Azure Static Web Apps (Angular) + App Service (API), deployed manually; no CI/CD (amended) |
| 014 | Search | Plain-word title search: every word must appear, whole or partial (author filter removed) |
| 015 | Angular version | Angular 21 (LTS) |
| 016 | Logging, error handling, configuration | Structured logs + OpenTelemetry, chained IExceptionHandlers, validated options, constants classes |
| 017 | Hardening and code quality | Per-IP rate limit, security headers, HSTS; Angular error interceptor; ESLint + Prettier |
| 018 | API style | Minimal APIs (endpoint groups) instead of MVC controllers |

---

## ADR-001: Search and paging run on the server

- **Decision:** The API keeps a cached snapshot of the newest stories (capped at 200 by default,
  configurable) and applies search and paging to it. Angular requests one page at a time:
  `GET /api/stories?page=&pageSize=&search=`.
- **Alternatives considered:**
  - Client-side: return all ~200 stories and filter/page in Angular.
  - Hybrid: page on the server and prefetch the next page in the client.
- **Reason:** Payloads stay small, search covers *all* cached stories (not just the visible page),
  and the business rules live in C# where they are easy to unit test. It also puts the
  .NET skills the challenge asks about front and centre.

## ADR-002: HybridCache for caching and stampede protection

- **Decision:** Use `Microsoft.Extensions.Caching.Hybrid` (`HybridCache`), with only the in-memory
  L1 tier for now.
- **Alternatives considered:**
  - `IMemoryCache` plus a hand-written `SemaphoreSlim` double-checked lock.
  - `IDistributedCache` backed by Redis.
- **Reason:** `HybridCache.GetOrCreateAsync` has stampede protection built in. When many callers
  ask for the same key at once, only one runs the factory and the rest await its result. That
  removes hand-written locking code (and the bugs that come with it). A Redis L2 tier can be
  added later without changing calling code. Redis on its own is extra infrastructure that one
  instance doesn't need.
- **Implementation notes:**
  - Cached DTOs are `sealed record`s marked `[ImmutableObject(true)]`, so HybridCache can hand out
    the same instance instead of making a defensive copy on every read.
  - Caching sits in Infrastructure as a decorator around the HN gateway (see ADR-007), so the
    Application layer knows nothing about caching.

## ADR-003: Split TTL, driven by requests

- **Decision:**
  - The ID list (`/v0/newstories.json`) is cached under `hn:newstories` for about **60 s**.
  - Each item (`/v0/item/{id}.json`) is cached under `hn:item:{id}` for about **10 min**.
  - All values are configurable through `HackerNewsOptions` in `appsettings.json`.
- **Alternatives considered:**
  - A `BackgroundService` that rebuilds a full snapshot on a timer.
  - One TTL on the whole assembled list.
- **Reason:** The ID list changes often, while a story's details rarely change. Once the ID list
  refreshes, only the handful of *new* IDs miss the cache, so a refresh is cheap and the data stays
  fresh. With a single snapshot TTL, every expiry would refetch all ~200 items. A background
  refresher gives lower latency but adds a hosted service, startup ordering and harder tests.
  **Trade-off we accept:** the first request after the ID list expires pays for the refresh.
- **Notes:**
  - A deleted or missing item (HN returns `null`) is cached as null, so it isn't refetched on every
    request.
  - A *failed* fetch (exception) is **not** cached, because the factory throws and HybridCache
    stores nothing. The next request retries.
- **Amendment (Phase 2, after a live measurement):**
  - A cold load of 200 items took **7.8 s**.
  - Two changes fixed it:
    1. The default parallelism went from 10 to **25**. That brought a cold load down to 3.7 s.
    2. `StoriesCacheWarmUpService`, a `BackgroundService`, fills the cache once at startup. It
       doesn't block startup or crash the host, and it can be turned off with
       `HackerNews:WarmUpOnStartup`.
  - The **first user request now takes about 100 ms**.
  - Requests still drive the cache (no timer-based refresh). A request that arrives during the
    warm-up joins the fetch already in progress through HybridCache's stampede protection.
  - Page-aware fetching was considered and rejected. It only helps unfiltered first pages, and
    it adds a second code path that would need to keep page totals consistent.

## ADR-004: Fetch details with bounded parallelism and return partial results

- **Decision:**
  - Fetch details with `Parallel.ForEachAsync` at a configurable degree of parallelism (default 10).
  - Every call is covered by the resilience timeouts (ADR-005).
  - Items that fail, are null, deleted, dead, not of type `story`, or have no title are skipped
    and logged. The endpoint returns whatever succeeded, in the original newest-first order.
  - If the ID list itself can't be fetched and nothing is cached, the API returns **503**
    ProblemDetails.
- **Alternatives considered:**
  - Bounded parallelism that fails the whole request if any item fails.
  - Unbounded `Task.WhenAll` over all IDs.
- **Reason:** One bad item should never blank the page. Unbounded fan-out floods the HN API and
  can exhaust the outbound socket pool. Ten at a time keeps a cold load quick without being abusive.

## ADR-005: Custom Polly v8 resilience pipeline (developer's choice)

- **Decision:**
  - Build a custom pipeline with `Microsoft.Extensions.Http.Resilience`'s
    `AddResilienceHandler("hn", builder => …)`, which hosts Polly v8 strategies inside the
    `IHttpClientFactory` pipeline.
  - Strategies, outermost first:
    1. **Total request timeout:** caps time across all retries.
    2. **Retry:** exponential backoff with jitter, about 3 attempts, on 5xx, 408, 429,
       `HttpRequestException` and per-attempt timeouts.
    3. **Circuit breaker:** opens when the failure ratio is high, so we stop hammering HN while
       it's down.
    4. **Per-attempt timeout:** stops a single slow call from eating the whole budget.
  - All thresholds come from options.
- **Alternatives considered:**
  - `AddStandardResilienceHandler()`, Microsoft's preconfigured pipeline. *This was the AI's
    recommendation.*
  - A plain `HttpClient.Timeout` with no retries.
- **Reason:** Choosing each strategy and its order explicitly shows we understand *why* the
  standard pipeline is built the way it is. The order matters: the per-attempt timeout sits
  inside the retry so a timed-out attempt can be retried, and the total timeout sits outside
  everything to bound worst-case latency.
- **Developer's rationale:** I wanted to choose each strategy and its order myself, so I can
  explain how the retry, the timeouts and the circuit breaker interact instead of relying on
  defaults I can't see.

## ADR-006: Paged response envelope and ProblemDetails errors

- **Decision:**
  - `GET /api/stories?page=1&pageSize=20&search=rust%20db` returns the envelope below.
    `search` is optional (see ADR-014 for how it matches).
  - The response envelope:
    ```json
    {
      "items": [
        { "id": 1, "title": "…", "url": "https://… | null", "domain": "example.com | null",
          "hnUrl": "https://news.ycombinator.com/item?id=1",
          "author": "…", "score": 0, "commentCount": 0, "publishedAt": "ISO-8601" }
      ],
      "page": 1, "pageSize": 20, "totalCount": 137, "totalPages": 7
    }
    ```
  - Validation: `1 ≤ page ≤ 10000`, `1 ≤ pageSize ≤ 50`, `search` up to 100 characters. Bad input
    returns **400** `ValidationProblemDetails`.
  - A page past the end returns **200** with empty `items` and the correct `totalPages`, so the
    client can recover.
  - HN unavailable with nothing cached returns **503** `ProblemDetails`. Unhandled exceptions
    return **500** `ProblemDetails` through `IExceptionHandler`.
  - Also exposed: an OpenAPI document (`MapOpenApi`) and `GET /health`.
- **Alternatives considered:**
  - The same contract under `/api/v1`.
  - A bare array with paging info in `X-Total-Count` headers.
- **Reason:** A self-describing envelope is easy to use and easy to assert on in tests.
  ProblemDetails (RFC 9457) is the ASP.NET Core standard error format. `hnUrl` is always present,
  so the UI handles stories without a URL with no extra logic.

## ADR-007: Clean Architecture solution layout (developer's choice)

- **Decision:**
  ```
  src/
    HackerNews.Domain          Story entity + rules (IsDisplayable, HnUrl); no dependencies
    HackerNews.Application     Query + handler, paging/search logic, PagedResult,
                               abstractions (INewestStoriesSource), validation
    HackerNews.Infrastructure  HN HttpClient, Polly pipeline, HybridCache decorator, options
    HackerNews.Api             Minimal API endpoints, DI composition root, ProblemDetails, CORS
  tests/
    HackerNews.Domain.Tests / HackerNews.Application.Tests / HackerNews.Infrastructure.Tests  (unit)
    HackerNews.Api.IntegrationTests  (WebApplicationFactory)
  ```
  Dependencies point inward only: Api → Application/Infrastructure → Domain.
- **Alternatives considered:**
  - A three-project Api / Core / Infrastructure split. *This was the AI's recommendation.*
  - One project with folders.
- **Reason:** The boundaries are enforced by the compiler, and the Application layer can be tested
  with no HTTP or caching involved.
- **Risk to keep in mind:** For one read endpoint this is a lot of structure. Each layer must earn
  its place, so no empty layers and no pass-through abstractions. Be ready to explain this
  trade-off in the interview.
- **Developer's rationale:** This is how I'd structure a real service that grows beyond one
  endpoint, and the brief judges design and structure. I kept each layer to code that earns its
  place.

## ADR-008: Hand-rolled query handlers instead of MediatR

- **Decision:**
  - A small abstraction in Application:
    `IQueryHandler<TQuery, TResult> { Task<TResult> HandleAsync(TQuery, CancellationToken) }`.
  - `GetNewestStoriesQuery` and its handler are registered in DI. The endpoint injects the handler
    directly.
- **Alternatives considered:**
  - MediatR v13+, which is commercially licensed.
  - Plain application services. *This was the AI's recommendation.*
- **Reason:** We get a CQRS-style shape (one class per use case, easy to test, room to add
  decorators) with no licensing question and no runtime magic. There's no reflection-based
  dispatch, so the call path from endpoint to handler is easy to follow.

## ADR-009: Target .NET 10 (LTS)

- **Decision:** `net10.0` for every project. A `global.json` documents the SDK.
- **Alternatives considered:** `net11.0` (STS), which matches the installed SDK.
- **Reason:** The LTS release is the professional default and has long support on Azure App
  Service.
- **Prerequisite:** The machine has SDK 11.0.100, which can build `net10.0`. Running the app and
  its tests still needs the **.NET 10 runtime** (ASP.NET Core 10) installed.

## ADR-010: Signals with URL-synced state

- **Decision:**
  - A page-level `StoriesPage` component owns the state as signals.
  - `search`, `page` and `pageSize` come from the route's query params (`?q=&page=&size=`), so
    links can be shared and back/forward works.
  - Data loads via `toObservable(params)` → debounce (search only) → `switchMap` → HTTP. The
    `switchMap` cancels stale requests.
  - Child components are presentational (`input()`/`output()`).
- **Alternatives considered:**
  - NgRx SignalStore.
  - A service built only on RxJS BehaviorSubjects.
- **Reason:** Signals are the direction modern Angular is taking. RxJS is kept only where it's
  clearly better: time-based operators and cancellation. A store library would be overkill for a
  single screen.

## ADR-011: UI direction

- **Decision:**
  - **Style:** editorial/typographic. A serif display face for headlines and a neutral sans-serif
    for metadata, a restrained palette with one HN-orange-inspired accent, and generous line height.
  - **Layout:** a dense list. Each row shows rank, title and domain. Stories without a URL link to
    the HN discussion and show a "Discussion" badge.
    - *Amendment:* score, relative time, comment count and finally author were removed during
      review, because the brief only requires title and link. Domain stays because it shows where
      the link goes. The API still returns the other fields.
  - **No footer**, as the developer decided during review.
  - **Theming:** light and dark themes using CSS custom properties. The default follows
    `prefers-color-scheme`, a toggle overrides it, and the choice is saved in `localStorage`.
  - **Accessibility:** WCAG 2.1 AA.
    - 4.5:1 text contrast in both themes and visible focus styles.
    - Paging uses a `<nav aria-label="Pagination">` with real buttons and `aria-current="page"`.
    - The search box has a label, and an `aria-live` region announces result counts.
    - `prefers-reduced-motion` is respected.
  - **Responsive:** mobile-first, with breakpoints around 600 px and 1024 px.
  - **States:** skeleton rows while loading, plus empty-search and error states with a Retry button.
- **Alternatives considered:**
  - Modern SaaS cards.
  - A terminal/monospace look.
  - A cards grid layout.
- **Reason:** HN content is text-only, so a typographic, information-dense list scans fastest and
  stays distinctive without decoration. It's also the easiest style to make meet AA contrast.

## ADR-012: Test tooling

- **Decision:**
  - **.NET:** xUnit v3, NSubstitute and AwesomeAssertions (the Apache-2.0 fork of
    FluentAssertions with the same `.Should()` API).
    - Unit tests cover the Domain, Application and Infrastructure layers. Infrastructure uses a
      fake `HttpMessageHandler` and `FakeTimeProvider` where time matters.
    - Integration tests use `WebApplicationFactory<Program>` with the HN source replaced by a stub.
  - **Angular:** Vitest (the Angular CLI default), `TestBed` and `HttpTestingController`.
  - **E2E:** none. *The developer chose this; the AI recommended a few Playwright smoke tests
    against a mocked API.*
- **Alternatives considered:**
  - Moq with FluentAssertions 7.x.
  - NUnit with Shouldly.
  - Jest, or Karma/Jasmine (deprecated).
  - Playwright run against a mocked API or the full stack.
- **Reason:** These tools are modern, fast and have no licensing issues. Without E2E tests,
  browser-level behaviour (keyboard paging, URL sync, debounce) has to be covered by component
  tests that drive the DOM, plus routing tests with `RouterTestingHarness`.
- **Developer's rationale for no E2E:** The brief asks for unit and integration tests, and the
  DOM-level component and routing tests already cover paging, search and URL sync. Browser
  downloads and E2E setup would add time and friction for anyone running the project locally, for
  little extra coverage.

## ADR-013: Azure Static Web Apps + App Service, GitHub Actions (developer's choice)

- **Decision:**
  - **Hosting:**
    - Angular on **Azure Static Web Apps**.
    - The API on **Azure App Service** (Linux, .NET 10).
  - **CORS:**
    - The API allows the SWA origin through a named CORS policy that reads
      `Cors:AllowedOrigins` from config.
    - Alternative: SWA "linked backend" (Standard plan) proxies `/api` to App Service and removes
      the need for CORS. We'll document both.
  - **API URL:** Angular gets the API base URL from `environment.*.ts`.
  - **CI:** GitHub Actions builds, tests and lints both apps on every PR. Merging to `main`
    deploys each app with its own job.
  - **Secrets:** deployment uses OIDC (federated credentials) instead of publish-profile secrets.
- **Alternatives considered:**
  - One App Service with the API serving the Angular static files. *This was the AI's
    recommendation:* one URL and no CORS.
  - CI only, with no deployment.
- **Reason:** Each app gets the hosting best suited to it. The static front end goes on a global
  CDN with free TLS, and the two can scale and deploy independently. The cost is CORS
  configuration and two pipelines.
- **Scope:** This is a **full deployment**. The developer will provide the Azure details.
  Azure resources and GitHub workflows are both set up as part of Phase 2.
- **Amendment (deployment step):**
  - The developer dropped CI/CD because the brief doesn't ask for it.
  - A working build/lint/test workflow was removed, and automated deployment was never built.
  - Both apps are deployed **manually from the Azure CLI**: a zip deploy for the API, and an
    upload of the built Angular files to Static Web Apps with the SWA CLI.
  - Tests are run locally before each deploy.
  - Hosting choices: an App Service **F1 (Free)** plan on Linux, Static Web Apps Free, and
    Application Insights on. The developer chose East US, but the deployed regions differ:
    - The subscription had **zero F1 quota** in East US, East US 2, Central US and West US 2, so
      the plan and API are in **West US 3**.
    - The Free Static Web Apps plan isn't offered in East US, so the website is in **East US 2**.
      Its content is served worldwide from a CDN either way.
  - The API has HTTPS Only (the platform redirects HTTP at the edge before it reaches the app),
    TLS 1.2 minimum, and FTP disabled. CORS allows only the Static Web App's origin.
  - The website's security headers, including a strict CSP, are set in
    `frontend/public/staticwebapp.config.json`.
    - Angular's critical-CSS inlining is turned off, so the page has no inline styles or event
      handlers.
    - The one inline script (the theme no-flash script in `index.html`) is allowed by its SHA-256
      hash. **If that script changes, the hash in the config must be updated.**
  - **Trade-off we accept:** F1 sleeps when idle, so the first visit after a quiet spell waits
    for startup and the cache warm-up.
- **Developer's rationale:** Separate hosting lets me release and scale the front end and the API
  independently, without rebuilding or restarting the other. The CORS setup is a small price for
  that.

## ADR-014: Plain-word title search (revised; author filter removed)

- **Decision (current):**
  - One search box. Users type ordinary words with no syntax (no quotes, no `*`).
  - The input is split on whitespace. A story matches when **every** word appears somewhere in its
    title, case-insensitively, in any order, as a whole or partial word.
    - Typing an exact title finds that story ("exact titles").
    - Partial words act as implicit wildcards: `kube netw` finds "Kubernetes networking explained"
      (wildcards without the user typing `*`).
    - Characters such as `"`, `*` and `+` are matched literally, so `c++` works.
  - The logic lives in `SearchTerms` (Application layer) and is unit-tested on its own.
- **Why the author filter was removed:** the developer noted that authors rarely repeat in the
  newest ~200 stories, so a filter by author nearly always returns one story. The filter, its
  `GET /api/stories/authors` endpoint, the `author` query parameter and the author name on each row
  were all removed.
- **Alternatives considered for search:**
  - Keep a single substring match of the whole phrase. Rejected because "rust database" would
    miss "Rust embedded database".
  - Real wildcard or quoted-phrase syntax. Rejected because the developer wants users to type plain
    words only.
  - Match any word (OR) instead of every word (AND). Rejected because each extra word should
    narrow results, not widen them.
- **Developer's direction:** remove the author filter; users type plain words and should get exact
  title matches and wildcard-like matches.

### Original decision (superseded)

- **Decision:** The brief asks for a feature that lets users "filter or find stories". These are
  treated as two separate operations:
  - **Find:** `search` does a case-insensitive *contains* match on the **title**. It's a free-text
    box with a 300 ms debounce.
  - **Filter:** `author` does a case-insensitive *exact* match on the **author**. You can set it
    in three ways:
    1. Click an author's name on any story row.
    2. Use the Author field, which suggests names from `GET /api/stories/authors` via a native
       `<input list>` / `<datalist>`.
    3. Open a shared URL with `?author=`.
    The active filter shows as a removable chip.
  - The two combine with AND, and both are kept in the URL (`?q=&author=`).
- **Alternatives considered:**
  - One box that matches title or author.
  - A contains match for author.
  - A `<select>` listing every author.
- **Reason:** Finding is about content you only partly remember, so a substring match on the
  title fits. Filtering is about a known, exact value, so an exact author match is predictable and
  can't partly match someone else's name. A `<select>` with ~150+ names is hard to use, and a
  datalist gives type-ahead with native accessibility.
- **Developer's direction:** find by title, filter by author.

## ADR-015: Angular 21 (LTS)

- **Decision:** Angular **21.2.x**, the current LTS line. It uses standalone components, zoneless
  change detection (the v21 default) and Vitest (the v21 default runner).
- **Alternatives considered:** Angular 22.3, the latest stable release with active support.
- **Reason:** The developer requires strict LTS. LTS releases get security and critical fixes,
  which is the safer choice for something meant for production. Angular 21 supports Node ≥ 24,
  so the installed Node 26 works.

## ADR-016: Logging, error handling and configuration

- **Decision:**
  - **Logging:**
    - `ILogger` with source-generated `[LoggerMessage]` methods. They're structured, avoid
      allocations, and give each event an id.
    - The console formatter comes from configuration: JSON in production, so log platforms
      can ingest it, and single-line text in Development.
    - `HttpLogging` writes one combined line per request: method, path, query, status and duration.
    - OpenTelemetry traces, metrics and logs go to Azure Monitor through
      `Azure.Monitor.OpenTelemetry.AspNetCore`. This only switches on when
      `APPLICATIONINSIGHTS_CONNECTION_STRING` is present, so local runs and tests send nothing
      anywhere.
    - Each failure is logged once, where it happens. Upper layers log only the outcome.
  - **Exception handling:** a chain of `IExceptionHandler`s, checked in registration order:
    1. `StoriesUnavailableException` → 503 ProblemDetails with `Retry-After`.
    2. A request the client cancelled → 499, logged at Information. It isn't a server error.
    3. Anything else → the error is logged, and the response is a generic 500 ProblemDetails.
    Every ProblemDetails response includes a `traceId` for correlation. Exception details never
    reach clients. Infrastructure turns transport errors into the port's
    `StoriesUnavailableException`, so the API never inspects HTTP or Polly exceptions.
  - **Configuration:**
    - Strongly typed options (`HackerNewsOptions`, `FrontendCorsOptions`) with `ValidateOnStart`.
      `HackerNewsOptions` uses a source-generated validator that also checks nested objects.
    - Environment variables override files (`HackerNews__MaxStories`, `Cors__AllowedOrigins__0`).
      That's how Azure App Service app settings are applied.
    - No secrets are kept in files.
  - **Constants:** literals live in one constants class per layer: `DomainConstants`,
    `StoryQueryLimits`, `HackerNewsConstants`/`HackerNewsDefaults`, `ApiRoutes`/`ApiConstants`/
    `ErrorMessages`. Code refers to these classes instead of repeating values.
- **Alternatives considered:**
  - Serilog.
  - The default exception handler on its own.
  - `ValidateDataAnnotations()`.
  - Literals kept in place in the code.
- **Reason:** These are built-in, vendor-neutral standards (`ILogger`, OpenTelemetry, RFC 9457
  ProblemDetails, the Options pattern). Bad configuration fails at deploy time instead of on the
  first request. Choosing the logging sink is a configuration decision, not a code change.
- **Developer's direction:** asked for industry-standard logging, exception handling and
  configuration, and for constants classes instead of hardcoded values.

## ADR-017: Security hardening and front-end code quality

- **Decision:**
  - **Rate limiting (API):** ASP.NET Core's built-in limiter. It's a fixed window per client IP,
    120 requests a minute by default, configurable under `RateLimiting`. It applies to
    `/api/stories` but not to `/health`. A rejected request gets a **429** ProblemDetails with
    `Retry-After`. The client IP is not logged, because it's personal data. On App Service the real
    client IP comes from `X-Forwarded-For`, which the platform enables with
    `ASPNETCORE_FORWARDEDHEADERS_ENABLED`.
  - **Security headers (API):** every response, including error responses, carries
    `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` and a
    CSP that allows nothing (`default-src 'none'; frame-ancestors 'none'`), since the API only
    returns JSON.
  - **HTTPS:** HSTS for one year outside Development. There's deliberately **no HTTPS redirect**:
    Microsoft advises APIs not to redirect, because a redirect means the request was already sent
    in clear text and API clients may not follow it. HTTPS is enforced by App Service's
    "HTTPS Only" setting instead. That redirects at the platform edge, so the app itself stays
    HTTPS-only.
  - **Angular HTTP error interceptor:** every failed call is logged once through a `Logger`
    service, with method, URL, status and the server `traceId`, and becomes an `ApiError` with a
    friendly message. Components never handle raw `HttpErrorResponse`s. Retrying stays a UI choice.
  - **ESLint + Prettier:** `angular-eslint` with the recommended TypeScript, template and template
    accessibility rules. It also bans `any`, and allows `console` only in the `Logger` (and
    `main.ts`, which runs before dependency injection exists). `eslint-config-prettier` lets
    Prettier own formatting. Scripts: `npm run lint`, `npm run format:check`.
- **Alternatives considered:**
  - Rate limiting only at the edge (Azure Front Door or API Management). That's extra cost and
    infrastructure for one small API.
  - A token-bucket or sliding-window limiter. A fixed window is the simplest to explain and to test.
  - `UseHttpsRedirection`.
  - Handling errors in each component with `catchError`.
- **Reason:** These close the gaps found in a standards review requested by the developer. Each
  one is covered by tests.
- **Developer's direction:** asked for the gaps found in the review to be fixed.

## ADR-018: Minimal APIs instead of MVC controllers

- **Decision:** The HTTP surface uses minimal APIs. `StoriesEndpoints` maps one route group,
  `MapGroup("/api/stories")`, with a `MapGet` that binds the query string through
  `[AsParameters] GetStoriesRequest`, calls the injected query handler and returns `TypedResults`.
  `/health` is a `MapHealthChecks` endpoint.
- **Alternatives considered:** `[ApiController]` controllers with attribute routing.
- **Reason:**
  - **Size:** there are two routes. A controller class, base type and attribute routing add
    ceremony without adding structure.
  - **Current default:** Microsoft recommends minimal APIs for new HTTP APIs, and the newer
    features ship there first.
  - **Nothing missing that we need:** dependency injection into the handler, route groups,
    endpoint filters, rate-limit and OpenAPI metadata, and .NET 10's built-in validation
    (`AddValidation`, which rejects invalid query values with a 400 ProblemDetails) all work
    without MVC.
  - **Documented and tested:** `TypedResults` makes the response type part of the method
    signature, so OpenAPI describes it without extra attributes. The endpoint holds no logic of
    its own, so it is tested end to end through `WebApplicationFactory` integration tests.
  - **Thin by design:** the endpoint only binds, dispatches and maps. Business rules stay in the
    Application layer (ADR-007, ADR-008), so moving to controllers later would touch one file.
- **When controllers would win:** a large API with many related actions per resource, heavy use of
  MVC filters or model binders, or a team standard built around controllers.

---

## Prerequisites identified during Phase 0

All of these were installed via winget at the start of Phase 1:

- .NET SDK 11.0.100, plus the .NET and ASP.NET Core **10.0.15** runtimes (ADR-009).
- Node.js v26.14.0 and npm 11.21.3.
- git 2.56.1.
