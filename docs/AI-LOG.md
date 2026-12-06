# AI Collaboration Log

AI assistant: Claude Code (Claude Opus 5.5, model id `claude-opus-5-5`) in VS Code.

How this log works:
- Each entry records the prompt **verbatim**, followed by a summary of what the AI suggested.
- The **"My decision"** line records the developer's verdict. At the developer's request, the AI
  drafted the verdicts for Entries 1–23 from the choices recorded in each entry (see Entry 26).
  Later entries are left for the developer.
- For multiple-choice interview answers, the selected option labels are recorded exactly as chosen.
- `[…]` marks text left out of a quoted prompt; `[redacted from log]` marks personal details.

---

## Entry 1: Challenge brief and request for a plan

**Prompt (verbatim):**

> Challenge Overview
> Using the Hacker News API, create a solution that allows users to view the newest stories from the feed.
>
> Your solution should include an Angular front-end application that communicates with a C# .NET Core RESTful API.
>
> Hacker News API:
> https://github.com/HackerNews/API
>
> Front-End Requirements (Angular)
> Your front-end UI should include:
>
> A list displaying the newest stories
>
> Each story should include:
>
> The title
>
> A link to the news article (note that some stories may not include a hyperlink)
>
> A search feature that allows users to filter or find stories
>
> A paging mechanism (displaying 200 stories on a single page is a bit much!)
>
> Automated tests for your code
>
> Back-End Requirements (C# .NET Core API)
> Your back-end API should include:
>
> Use of dependency injection (since it's built in, we encourage you to leverage it)
>
> Caching of the newest stories
>
> Automated tests for your code
>
> While an Angular-only solution could work for this scenario, we specifically want to see your C# and .NET Core experience in action.
>
> Evaluation Criteria
> Your submission will be evaluated based on:
>
> Elegance and structure of the design
>
> Clarity and readability of the code
>
> Effective use of automated testing (unit and integration)
>
> Demonstrated understanding of:
>
> ASP.NET Core
>
> Angular
>
> C#
>
> TypeScript
>
> Dependency injection
>
> Effectiveness in partnering with AI tools
>
> Ability to validate and reason about AI-generated output
>
> README Requirement (Mandatory)
> You must include a README.md file in your repository that outlines:
>
> Key prompts used during planning, coding, and debugging
>
> How AI suggestions were:
>
> Accepted
>
> Modified
>
> Rejected
>
> Planning & Design
> Breaking down the problem and clarifying requirements
>
> Designing front-end and back-end architecture
>
> Don't jump in and start developing give me plan

**AI suggestion (summary):**
- Noted that the HN API has no batch endpoint: `newstories.json` returns up to 500 IDs and each
  item needs its own call. That cost is the main reason the backend needs caching.
- Proposed doing search and paging on the server, over a cached list of about 200 stories.
- Proposed caching the ID list for a short time and each item for longer.
- Proposed fetching item details with bounded parallelism, using a typed HttpClient with a
  resilience handler.
- Proposed a 3-project backend: Api / Core / Infrastructure.
- Proposed an Angular page made of a stories-page container plus presentational list, item,
  search-box and paginator components.
- Proposed xUnit unit tests, `WebApplicationFactory` integration tests, and `HttpTestingController`
  for Angular.
- Listed design-time suggestions the AI itself would reject or modify:
  - Fetching items one at a time.
  - Unbounded `Task.WhenAll` over all IDs.
  - Caching each page separately.
  - Searching only the current page in the client.
- Asked about versions, UI library, story cap and project location.

**My decision:** Modified – reason: I liked the overall approach (server-side search and paging over a cached snapshot, split cache lifetimes, bounded parallel fetching), but before any code I asked to be interviewed on each decision, and I later chose four Clean Architecture layers instead of the proposed three projects.

---

## Entry 2: Working rules and Phase 0 kickoff

**Prompt (verbatim):**

> You are my pair-programming partner for a take-home coding challenge. Build an
> original, end-to-end solution from scratch. […] I must be able to explain every line, so explain non-obvious
> decisions as you go.
>
> ## Challenge
> Using the Hacker News API (https://github.com/HackerNews/API), build an app
> that shows the newest stories.
> - Front end: Angular (latest LTS, standalone components, signals where sensible)
> - Back end: C# ASP.NET Core Web API (.NET 8 or later)
>
> ### Front-end requirements
> - List of newest stories, each showing the title and a link to the article
>   (some stories have no URL; handle that gracefully, e.g. link to the HN
>   discussion page and show a visual indicator)
> - Search/filter feature
> - Paging (configurable page size, not all 200 at once)
> - Automated tests (components + services)
>
> ### Back-end requirements
> - Built-in dependency injection throughout
> - Caching of newest stories (explain cache strategy, expiry, and how
>   concurrent requests are handled)
> - Automated tests: unit tests AND integration tests (WebApplicationFactory)
>
> ## Working rules
> 1. PHASE 0 – Before writing any code, interview me. Ask 8–12 architecture
>    questions ONE GROUP AT A TIME and wait for my answers. Cover at least:
>    - Where paging/search happens (server vs client) and why
>    - Cache: IMemoryCache vs HybridCache vs distributed; TTL; stampede protection
>    - Fetching ~200 item details: parallelism limit, timeouts, partial failures
>    - Resilience (Polly / Microsoft.Extensions.Http.Resilience) yes/no
>    - API shape: endpoints, DTOs, paging response contract, error format (ProblemDetails)
>    - Project layout (Api / Application / Infrastructure / Tests) vs single project
>    - Angular state approach (signals vs RxJS store), routing, URL-synced search/page
>    - UI direction: visual style, layout (cards vs dense list), dark mode,
>      accessibility target (WCAG AA), responsive breakpoints
>    - Test tooling: xUnit/NUnit, Moq/NSubstitute, FluentAssertions;
>      Jest vs Karma/Jasmine; Playwright for E2E or not
>    - Deployment: Azure App Service (one app or two), CI via GitHub Actions
>    After I answer, write the decisions to docs/ARCHITECTURE.md as ADR-style
>    entries (Decision / Alternatives considered / Reason).
>
> 2. PHASE 1 – Propose a plan: folder structure, endpoints, components, and a
>    test plan listing edge cases (missing URL, deleted/dead items, null titles,
>    empty search results, last partial page, out-of-range page numbers, HN API
>    timeout, cache expiry). Wait for my approval.
>
> 3. PHASE 2 – Implement in small, reviewable increments: back end first with
>    tests, then front end with tests. After each increment, run the build and
>    tests and show me the results. Do not move on while tests are failing.
>
> 4. PROMPT LOG – Maintain docs/AI-LOG.md throughout. For each significant
>    exchange, record: the prompt I gave (verbatim), a summary of what you
>    suggested, and leave a field "My decision: Accepted / Modified / Rejected
>    – reason:" for ME to fill in. Never fill in my decision or invent prompts.
>
> 5. UI – Give it a distinctive, polished design based on my Phase 0 answers:
>    a clear typographic hierarchy, story metadata (score, author, relative
>    time, comment count), skeleton loading states, empty and error states,
>    keyboard-accessible paging, and debounced search.
>
> 6. FINISH – Generate README.md with: overview, architecture diagram (Mermaid),
>    how to run locally (both apps), how to run tests, deployment notes, and a
>    "Working with AI" section built from docs/AI-LOG.md and my recorded
>    decisions. Then list anything I should review or understand before an
>    interview walkthrough.
>
> Start with Phase 0 now.

**AI suggestion (summary):**
- Checked the environment:
  - .NET SDK 11.0.100 is installed.
  - Node, npm, the Angular CLI and git are not installed.
- Ran a 4-group interview with 12 questions, each with a recommended option and trade-offs,
  plus one follow-up about MediatR licensing.
- Raised licensing concerns the developer should know about:
  - MediatR v13+ needs a commercial license.
  - FluentAssertions v8+ needs a commercial license. AwesomeAssertions is the Apache-2.0 fork.

**My decision:** Accepted – reason: the interview format worked as I asked, and I took the licensing warnings, so the project avoids MediatR and uses AwesomeAssertions instead of FluentAssertions v8.

---

## Entry 3: Phase 0 interview answers

**Answers given (verbatim option labels selected):**

| Question | AI recommendation | Developer's answer |
|----------|-------------------|--------------------|
| Where should search/paging happen? | Server-side | Server-side (Recommended) |
| Cache technology & stampede handling | HybridCache | HybridCache (Recommended) |
| Cache expiry strategy | Split TTL | Split TTL (Recommended) |
| Fetching ~200 item details | Bounded + partial | Bounded + partial (Recommended) |
| HTTP resilience | Standard handler | **Custom Polly pipeline** |
| API contract | Paged + ProblemDetails | Paged + ProblemDetails (Recommended) |
| Solution layout | Api / Core / Infra | **Full Clean Architecture** |
| .NET target | net10.0 LTS | net10.0 LTS (Recommended) |
| Use-case dispatch (follow-up) | Plain app services | **Hand-rolled handlers** |
| Angular state | Signals + URL sync | Signals + URL sync (Recommended) |
| Visual style | Editorial / typographic | Editorial / typographic (Recommended) |
| Story layout | Dense list | Dense list (Recommended) |
| .NET test stack | xUnit + NSubstitute + AwesomeAssertions | xUnit+NSubstitute+Awesome (Rec.) |
| Angular test runner | Vitest | Vitest (Recommended) |
| E2E tests | Playwright, mocked API | **No E2E** |
| Deployment & CI | One App Service + GH Actions | **Static Web Apps + App Service** |

**AI suggestion (summary):**
- Recorded every decision as ADR-001 to ADR-013 in `docs/ARCHITECTURE.md`.
- For the five answers that differ from the AI's recommendation, the AI wrote down the
  consequences:
  - **Custom Polly:** strategies are listed outermost first: total timeout, retry, circuit
    breaker, per-attempt timeout.
  - **Clean Architecture:** risk of over-engineering for one endpoint, so no empty or
    pass-through layers.
  - **Hand-rolled handlers:** no reflection-based dispatch.
  - **No E2E:** browser behaviour has to be covered by DOM-level component and routing tests.
  - **Static Web Apps + App Service:** needs a CORS policy, or SWA's linked backend.
- Left a "Developer's rationale: _(fill in)_" placeholder on those ADRs.

**My decision:** Modified – reason: I took 11 of the 16 recommendations and overrode 5 (custom Polly pipeline, full Clean Architecture, hand-rolled handlers, no E2E, Static Web Apps + App Service). My reasons are in the ADRs.

---

## Entry 4: Install prerequisites and start Phase 1

**Prompt (verbatim):**

> can you install those and start the next phase

**AI suggestion (summary):**
- Installed the .NET and ASP.NET Core 10 runtimes, Node.js LTS and git via `winget`.
- Checked the Angular CLI versions: 22.3.0 is the latest stable, 21.2.x is LTS, and both support
  Node 26.
- Wrote `docs/PLAN.md`:
  - Repository layout and a per-layer design (Domain / Application / Infrastructure / Api).
  - The caching decorator, kept transient so it doesn't capture a typed `HttpClient` in a
    singleton.
  - .NET 10 built-in minimal-API validation.
  - The Angular component tree and state flow.
  - An edge-case test matrix mapped to layers, and 11 Phase 2 increments.
- Asked the developer to confirm six open points:
  - Angular 22 vs 21 LTS.
  - Which fields search covers.
  - Where validation lives.
  - Fonts.
  - Page sizes.
  - No Azure provisioning unless asked.

**My decision:** Modified – reason: I approved the plan with changes: Angular 21 for strict LTS instead of 22, a find/filter split for search, and a full Azure deployment.

---

## Entry 5: Plan feedback (Angular 21, find vs filter, full deployment)

**Prompt (verbatim):**

> use v21 because I want strict LTS
> see they have asked for search feature which allows filter or find so for finding we will use title and for filtering we will use author
> I'll give azure details which are needed so do full deployment

**AI suggestion (summary):**
- Recorded Angular 21 LTS as ADR-015.
- Turned the find/filter direction into ADR-014:
  - Find: `search` does a case-insensitive *contains* match on the title, debounced.
  - Filter: `author` does a case-insensitive *exact* match. It can be set by clicking an author on
    a row, through an Author field with `<datalist>` suggestions from a new
    `GET /api/stories/authors` endpoint, or via the URL. The active filter shows as a removable
    chip.
  - Find and filter combine with AND, and both are kept in the URL.
- Added test cases for the split, e.g. an author name typed into the find box must *not* match.
- Expanded increment 10 into real Azure provisioning plus GitHub OIDC deployment, and listed the
  Azure/GitHub details needed.
- Took the defaults for the points the developer didn't mention: validation location, fonts and
  page sizes.
- Started Phase 2.

**My decision:** Accepted – reason: the AI turned my find/filter direction into ADR-014 and the test cases I expected. I later replaced the author filter (Entry 12).

---

## Entry 6: Phase 2 increments 1–2 and the Smart App Control blocker

**Prompts (verbatim):**

> do you have github credentials or repo or should I give it I have turned off smart app control

(The developer also chose "Turn off Smart App Control" from the multiple-choice options.)

**AI suggestion (summary):**
- **Increment 1 (scaffold):**
  - Created the git repo, `.editorconfig`, central package management and `HackerNews.slnx`
    (4 source projects, 4 test projects).
  - The first `dotnet sln add` call silently produced an empty solution, so the AI wrote the
    `.slnx` by hand.
  - xUnit v3 (4.x) failed with "VSTest target is no longer supported". The fix was to opt in to
    Microsoft.Testing.Platform in `global.json` and drop `Microsoft.NET.Test.Sdk`,
    `xunit.runner.visualstudio` and coverlet in favour of `Microsoft.Testing.Extensions.CodeCoverage`.
- **Smart App Control:**
  - It blocked the locally built test executables. The AI's first workaround (`UseAppHost=false`)
    was wrong: the Code Integrity event log showed SAC also blocking the unsigned *DLLs*.
  - The AI reverted the workaround and offered three options: turn SAC off, WSL2, or Codespaces.
- **Increment 2 (Domain):**
  - `Story` with `TryCreate`: invariants, trimming, clamping negative counts to zero, a safe
    http(s)-only URL parser, `Domain` and `DiscussionUrl`.
  - 26 unit tests, all passing once SAC was off.
- Explained that the AI has no GitHub or Azure credentials, and that the developer must sign in
  to the GitHub CLI and Azure CLI themselves.

**My decision:** Modified – reason: I accepted increments 1 and 2, but the AI's first Smart App Control workaround (UseAppHost=false) was wrong, as the event log showed. I chose to turn Smart App Control off instead.

---

## Entry 7: Git identity and sequencing

**Prompts (verbatim):**

> No don't use tjem

> don't use those git creds

> what should i name my repo in github

> or else complete development and testing once done we will talk about github and azure

> Name:[redacted from log]
> Email:[redacted from log]

(The name and email were set only as repo-local git config. They're left out of this log because it
will be published.)

**AI suggestion (summary):**
- Before these prompts, the AI was about to commit with the machine's existing global git identity.
  It stopped, asked which identity to use, and committed nothing until it got an answer.
- Applied the supplied identity with `git config --local`, so the global config stayed unchanged.
- Suggested `hn-newest-stories` as the repository name.
- Postponed GitHub and Azure until development and testing are done.
- Committed only increments that had passed their tests.

**My decision:** Accepted – reason: it stopped before using the machine's global git identity, used only my repo-local identity, and waited for GitHub and Azure until development and testing were done.

---

## Entry 8: Engineering standards (documentation, SOLID, logging, configuration, constants)

**Prompts (verbatim):**

> add proper documentation but overdo it
> use proper naming standards conventions and solid principles and design patterns where needed

> but don't overdo documentation

> use proper logging and exception handling and configuration mechanism to industry standards

> don't hardcode the values use constants file or struct file and refer it

**AI suggestion (summary):**
- **Documentation:**
  - XML doc comments only where they explain *why*. The comment that pointed at a class that
    didn't exist yet was trimmed.
  - Recorded the final shape in ADR-016.
- **Design patterns, each used for a stated reason:**
  - Decorator: `CachingHackerNewsApiClient`.
  - Adapter for the Application port: `NewestStoriesSource`.
  - Mapper: `HnItemMapper`.
  - Options pattern.
  - Chain of responsibility: the `IExceptionHandler` chain.
- **Logging:**
  - `[LoggerMessage]` source generation.
  - JSON console output in production, chosen by configuration.
  - A combined per-request `HttpLogging` line.
  - Azure Monitor OpenTelemetry, switched on only when a connection string is set.
- **Exception handling:**
  - 503 with `Retry-After` for upstream outages.
  - 499 for requests the client aborted.
  - A generic 500 for anything else.
  - Every response includes a `traceId` and never exception details.
- **Configuration:**
  - The CORS policy is built from a validated options class, configured lazily so overrides always
    apply.
  - Startup fails if any options are invalid.
- **Constants:**
  - Introduced `DomainConstants`, `StoryQueryLimits`, `HackerNewsConstants`, `HackerNewsDefaults`,
    `ApiRoutes`, `ApiConstants` and `ErrorMessages`.
  - Explained that C# uses `static class` with `const` / `static readonly`, not `struct`, for
    constants.
- **Integration tests:** 21 tests with `WebApplicationFactory`, where only the network is replaced
  by an in-memory fake HN server.
- **Results:**
  - 125/125 backend tests pass.
  - A live smoke test against Hacker News found a **7.5 s cold first request**. The AI raised this
    as a finding instead of quietly changing the design.

**My decision:** Accepted – reason: logging, error handling, configuration and constants now follow the standards I asked for, documentation stays short, and the slow cold start was raised as a finding instead of being hidden.

---

## Entry 9: Cold-start performance

**Prompts (verbatim):**

> did you implement pagination or not

> for A can the interviewer run in their local easily

**AI suggestion (summary):**
- **Pagination:**
  - Confirmed it is implemented server-side, using evidence from the live smoke test
    (`pageSize=3` returned 3 items, `totalPages: 67`).
  - Explained that paging limits what is *sent to the browser*, not what is *fetched from HN*.
    Search, the author filter and correct page totals all need the full snapshot, because HN has
    no batch or search endpoint.
- **Measuring before changing:**
  - Used an environment-variable override to compare parallelism 10 against 25 on a cold load:
    7.8 s vs 3.7 s.
  - Offered four options: A (25 + startup warm-up), B (25 only), C (page-aware fetching),
    D (keep as is).
  - Recommended A and argued against C.
- **Running locally:**
  - Confirmed that A needs nothing extra to run locally.
  - It runs in-process and in the background, and it is safe offline (logs a warning instead of
    crashing).
  - It can be turned off with `HackerNews:WarmUpOnStartup`.
- **Implemented A:**
  - `StoriesCacheWarmUpService` plus 3 unit tests and 1 integration test.
  - Integration tests turn the warm-up off by default so they stay deterministic.
- **Live result:** the first user request dropped from 7.8 s to **102 ms**, and the warm-up took
  3.7 s in the background.

**My decision:** Accepted – reason: I chose option A (parallelism 25 plus a startup warm-up) from the four measured options. It needs nothing extra to run locally, and the first request dropped from 7.8 s to about 100 ms.

---

## Entry 10: Frontend build-out (continuing Entry 7's "complete development and testing")

There was no new prompt. The work continued under the instruction quoted in Entry 7.

**AI suggestion (summary):**
- **Scaffold:**
  - Angular 21.2 LTS (pinned with `@angular/cli@21`), standalone, zoneless, Vitest, strict
    templates.
  - Follows the Angular 20+ file-naming convention (`story-row.ts`, class `StoryRow`).
- **Architecture:**
  - `StoriesPage` is the only component with state, and the URL is the single source of truth
    (ADR-010). The flow is: URL → `query` signal → `switchMap` request → `state` signal →
    presentational children.
  - User actions only navigate.
  - Constants live in `app.constants.ts` and `messages.constants.ts`, and they mirror the
    backend's limits.
- **Problems found and how they were handled:**
  - **Node 26 `localStorage`:** Node ≥ 25's built-in global `localStorage` is `undefined` without
    a flag and hides jsdom's. The AI added an in-memory `Storage` for tests and made
    `ThemeService` cope with storage that throws, as Safari private mode does.
  - **Test helper in the production build:** the build picked up `src/testing/`. Fixed by
    excluding it in `tsconfig.app.json`.
  - **3 failing tests, each checked for root cause:**
    - 2 were a faulty test helper that matched button text with `startsWith`, while the real text
      starts with an arrow.
    - 1 was the debounce test. Two guesses about fake timers didn't fix it. The AI then ran the
      test with real timers, which **proved the component was correct** and the problem was fake
      timers interacting with zoneless scheduling. The final test waits briefly with real timers
      and asserts that nothing fires before the debounce period ends.
- **Accessibility:**
  - Computed WCAG contrast for 24 text/background pairs across both themes. All pass AA; the
    lowest is 5.06:1.
  - Also included:
    - a skip link,
    - a labelled pagination `nav` with `aria-current`,
    - `role="status"` result summaries and a `role="alert"` error panel,
    - focus moving to the results heading after paging,
    - "opens in a new tab" text for screen readers,
    - a no-flash theme script.
- **End-to-end check:** ran the API and `ng serve` together; the dev proxy works and live search
  answers in 84 ms.
- **Results:**
  - 91 frontend tests and 129 backend tests pass.
  - The production bundle is 70 kB gzipped initially, plus a 7.8 kB lazy chunk.

**My decision:** Accepted – reason: the front end follows the agreed design. The failing tests were traced to their real causes instead of being patched over.

---

## Entry 11: Manual review of the running app, and trimming scope

**Prompts (verbatim):**

> I want to check the app on how it works before deployment

> remove the footer
>
> [pasted from the brief:] Each story should include: The title / A link to the news article (note
> that some stories may not include a hyperlink)
>
> are we overproviding details like comments author name points and site?

> keep only author and domain drop others as they are not needed

**AI suggestion (summary):**
- Started both apps in the background and opened the browser, with a checklist of things to try.
- Found and stopped a dev server it had left running on port 4200 during an earlier check, then
  started a fresh one.
- Removed the footer.
- **On whether the app shows too much:**
  - Agreed that the brief only needs title and link.
  - Argued that author is *required* by the author filter (clicking the name is the filter) and
    that domain supports "a link to the article". Points, time and comments were optional extras
    from the developer's own rule 5.
  - Recommended keeping everything. The developer chose to keep only author and domain.
- **Implemented the developer's choice:**
  - Removed points, time and comments from the UI and the frontend `Story` model.
  - Deleted the now-unused relative-time and plural pipes and their tests, so no dead code is left.
  - Kept the fields in the API, since an API describes the resource and not one screen, and
    offered to trim the API as well.
- **Results:** 81 frontend tests pass. ADR-011 was amended.

**My decision:** Modified – reason: the AI recommended keeping all the story details, but the brief only needs title and link, so I kept only author and domain and dropped points, time and comments.

---

## Entry 12: Removing the author filter and plain-word search

**Prompts (verbatim):**

> I don't think we need author filter as there are no repetitive authors but search should search for exact titles and also for wildcards

Answers to the AI's clarifying questions:

> Search: users will type whatever word they want we need to show the results based on the word they will not enter " or *
>
> Author text on rows: Remove it (Rec.)
>
> API scope: Remove everywhere (Rec.)

**AI suggestion (summary):**
- Asked three clarifying questions: what "wildcards" means for users, whether to keep the author
  name on rows, and whether to remove the author filter from the API too.
- **Search:** pointed out that the old single-substring match already found exact titles and
  partial words, but missed multi-word queries in a different order. Implemented `SearchTerms`:
  split the input on whitespace, and match a title when every word appears in it
  (case-insensitive, any order, partial words allowed). No query syntax; `"`, `*` and `+` are
  matched literally.
- **Author:** removed it everywhere:
  - API: the `author` parameter and its validation limit, the `GetAuthors` query, handler and
    endpoint, and their routes and DI registration.
  - UI: the author filter component and its styles, the author button on rows, and the author
    URL parameter. An old link with `?author=` is ignored.
  - Kept `author` in the API response and the domain model, because HN data is validated on it
    and the API describes the resource rather than one screen.
- Added a hint under the search box that explains the matching, and updated the empty state.
- Rewrote ADR-014 (the original is kept as "superseded"), and updated ADR-006, ADR-011 and PLAN.md.
- **Results:** 137 backend tests and 75 frontend tests pass, and the production build succeeds.

**My decision:** Accepted – reason: after the clarifying questions, plain-word search matches how users actually type, and removing the author filter everywhere left no dead code.

---

## Entry 13: Search scope and how stories are linked

**Prompts (verbatim):**

> is the search happening from front-end or is it happening from all 500 stories
> also should we add button for the link or is it okay as the title as hyperlink what do usually businesses do on that

> but ideally I think search should search for all news stories available instead of newest

Answer to the AI's clarifying question (search scope):

> Keep 200

**AI suggestion (summary):**
- **Where search runs:** on the server, over the cached snapshot of the newest 200 stories
  (`HackerNews:MaxStories`). The browser only debounces and sends the words. 200 was chosen
  because a cold load fetches every item one by one (about 3.7 s for 200, roughly 2.5 times that
  for 500).
- **Link button:** recommended keeping the title as the link. This is standard on news and link
  lists (Hacker News, Reddit, Google News). A separate button adds clutter and a duplicate stop for
  screen readers. The domain and the "Discussion" badge already show where a link goes.
- **Searching all stories:** explained that the official HN API has no search, so searching all
  stories would need Algolia's HN Search API, a third-party service outside the brief's
  newest-stories scope. Recommended raising the limit to all 500 newest stories instead, and
  offered "keep 200" and an Algolia hybrid as options.
- The developer chose to keep 200. No code changed.

**My decision:** Modified – reason: I accepted keeping the title as the link, but rejected raising the limit to 500 stories and kept 200 to keep the cold load fast.

---

## Entry 14: Configurability and the repo location

**Prompts (verbatim):**

> but the maxstories is configurable right

> where I can check the repo

**AI suggestion (summary):**
- Confirmed that `MaxStories` can be set in `appsettings.json`, as the environment variable
  `HackerNews__MaxStories`, in App Service app settings, or on the command line. It is validated
  at startup (1–500).
- Explained that the repo is local only until the GitHub step,
  and that the developer will run `gh auth login` themselves.

**My decision:** Accepted – reason: confirmed MaxStories is configurable and validated at startup.

---

## Entry 15: Standards review and hardening

**Prompts (verbatim):**

> okay before we do the deployment and source control
> I'll ask few things
> Did our app have following things
> 1)Solid principles
> 2)Design patterns as per need
> 3)code maintainability
> 4)code readbility
> 5)Scalability and security
> 6)logging and tracebility
> 7)Performance and Resource Management
> for dotnet app
>
> [pasted:] Angular coding standards
> 1. Naming conventions – PascalCase for components/classes, camelCase for variables and methods
> 2. Component structure – Keep components small; separate business logic into services
> 3. Folder structure – Organize by feature rather than technical layer
> 4. TypeScript – Enable strict mode; avoid any
> 5. API calls – Use Angular HttpClient through services
> 6. Error handling – Centralized HTTP error handling using an interceptor
> 7. State management – Use RxJS or Angular Signals; avoid unnecessary state libraries
> 8. Code quality – ESLint and Prettier
> 9. Security – Avoid direct DOM manipulation and sanitize untrusted content
> 10. Testing – Unit tests for services and important components

> yes fix them

**AI suggestion (summary):**
- Checked the code against both lists instead of answering from memory. Reported that most areas
  were met and named four gaps:
  1. no rate limiting;
  2. no security headers or HSTS;
  3. no Angular HTTP interceptor;
  4. no ESLint (Prettier was configured but had never been run).
- **Fixed them:**
  - Per-IP fixed-window rate limiting with 429 ProblemDetails.
  - Security headers on all responses, including error responses.
  - HSTS in production, with HTTPS enforced by App Service rather than a redirect.
  - A functional HTTP error interceptor with an `ApiError` type and a `Logger` service.
  - ESLint (`angular-eslint`, no `any`, no stray `console`) with Prettier, applied to every file.
- Added ADR-017.
- **Results:** 146 backend tests (9 new) and 82 frontend tests (7 new) pass. Lint, the Prettier
  check and the production build are clean.

**My decision:** Accepted – reason: the review was checked against the code, and all four gaps (rate limiting, security headers and HSTS, HTTP interceptor, ESLint) were fixed with tests.

---

## Entry 16: Page-size picker beside the result summary

**Prompt (verbatim):**

> should give the per page option at the top beside showing 1-20

**AI suggestion (summary):**
- Moved "Per page" out of the bottom pagination bar into a small `PageSizeSelect` component in the
  results header, next to "Showing 1–20 of N stories". It's a native `<select>` with a visible
  `<label for>`.
- The picker reads the page size from the URL, so it stays visible and stable while loading.
- The bottom bar now holds only page navigation and is hidden when there is a single page.
- **Results:** 83 frontend tests pass. Lint, the Prettier check and the build are clean.

**My decision:** Accepted – reason: the page-size picker sits where I asked, next to the result summary.

---

## Entry 17: Source control, and dropping CI/CD

**Prompts (verbatim):**

> okay let's do the source control and deployment

> give me the window to enter creds

> first let's finish github one is it done

> I don't think we need ci/cd pipeline as it's not asked anywhere incase we are taking lot of time there

Answers to the AI's clarifying questions:

> Repo access: Public (Rec.)
>
> API plan: F1 Free
>
> Region: East US
>
> Monitoring: Yes (Rec.)
>
> CI workflow: Remove it entirely

**AI suggestion (summary):**
- Installed the GitHub CLI and Azure CLI with winget. Opened a separate PowerShell window so the
  developer could sign in to both; the AI never saw the credentials.
- Before publishing, scanned the repo for secrets and personal data. Nothing was found apart from
  a local folder path in this log, which was removed.
- Created the public repo `hn-newest-stories` and pushed. The push used only the developer's `gh`
  sign-in, not any other Git credentials stored on the machine.
- Wrote a CI/CD workflow. The first run failed because `dotnet test` ran outside `backend/`,
  where `global.json` doesn't apply. That was fixed and the run passed.
- The developer then decided CI/CD isn't needed. The AI recommended keeping the build/test check,
  since it was already passing. The developer chose to remove it entirely, so deployment will be
  done manually with the Azure CLI. ADR-013 was amended.

**My decision:** Rejected – reason: the AI recommended keeping the passing build and test workflow, but CI/CD isn't required by the brief, so I removed it and deploy manually. I also chose F1 Free over B1 to avoid cost.

---

## Entry 18: Azure deployment

**Prompt (verbatim):**

> okay signed in azure do the deployment

**AI suggestion (summary):**
- Registered the resource providers a new subscription needs and confirmed that App Service
  supports .NET 10 on Linux.
- Created the resource group, Log Analytics, Application Insights and a Free Static Web App.
- **The F1 plan failed in East US:** the subscription had zero F1 quota there. The AI tried other
  regions and found quota in **West US 3**, where it created the plan and the API. The Static Web
  App went to East US 2, because the Free plan isn't offered in East US.
- Configured the API:
  - HTTPS Only, TLS 1.2 minimum, FTP off, and an explicit startup command;
  - CORS set to the website's origin;
  - Application Insights connected through an app setting (no secrets in the repo).
- Pointed the Angular production build at the API URL. Added `staticwebapp.config.json` with SPA
  routing and security headers, including a strict CSP:
  - Turned off critical-CSS inlining, so the page has no inline styles or event handlers.
  - Allowed the theme script by its SHA-256 hash.
- Ran all tests before deploying (146 backend, 83 frontend, plus lint and the format check).
- Deployed the API with a zip deploy, and the website with the SWA CLI. The deployment key went
  from Azure to the upload tool without being printed.
- **Verified the live site:**
  - Health is 200, stories load in about 0.4 s, and search works.
  - HSTS and the security headers are present; CORS allows only the site, and HTTP redirects to
    HTTPS.
  - A headless Edge browser rendered 20 stories under the CSP, the theme script ran, and a shared
    search link worked.

**My decision:** Accepted – reason: the deployment works. Moving to West US 3 and East US 2 was forced by quota and plan availability, and the live site was verified.

---

## Entry 19: README, and making the first run work

**Prompt (verbatim):**

> yes write the detailed readme and steps to run locally should work perfectly in the first run along with tests

**AI suggestion (summary):**
- Before writing, removed four things that could trip up a reviewer's first run:
  1. Moved `global.json` to the repo root. In `backend/` it only applied inside that folder, so
     `dotnet test` from the root failed; the same bug hit CI.
  2. Turned off the Angular CLI analytics prompt, which blocks the terminal on first use.
  3. Made `npm test` run once instead of staying in watch mode, and added `test:watch`.
  4. Replaced the `packageManager` pin, which can trigger Corepack prompts, with an `engines`
     range.
- Wrote README.md covering:
  - the features mapped to the brief, a Mermaid architecture diagram and the repo layout;
  - prerequisites, the run steps with the output to expect, and the tests with expected counts;
  - configuration, the API reference and the design decisions;
  - the manual Azure deployment, troubleshooting, and "Working with AI".
- **Verified the README from a fresh clone, following it exactly:**
  - 146 backend tests pass.
  - `npm ci`, 83 frontend tests, lint, the format check and the build all pass.
  - The API starts and warms the cache (200 stories in 3.8 s), and `npm start` runs with no
    prompt.
  - A headless browser rendered 20 stories through the dev proxy.
  - One leftover dev server from earlier work was holding port 4200; it was stopped. That's an
    environment issue, not a README issue.

**My decision:** Accepted – reason: the README was verified from a fresh clone, and the four first-run problems it found were fixed.

---

## Entry 20: Download links in the README

**Prompt (verbatim):**

> did you include links for node and angular download

**AI suggestion (summary):**
- Only .NET had a link. Added download links for the .NET 10 SDK, Node.js and Git to the
  prerequisites table.
- Explained that Angular needs no separate download: `npm ci` installs the project's own Angular
  CLI (v21), which `npm start`, `npm test` and `npm run build` use. A global CLI isn't needed, and
  a different global version won't interfere.
- Added an optional editor line.

**My decision:** Accepted – reason: download links were added. Angular needs no separate download because npm ci installs the project's own CLI.
---

## Entry 21: Shorter deployment section in the README

**Prompt (verbatim):**

> also remove the deployment section or minimize it in a simple way

**AI suggestion (summary):**
- Cut the README's Deployment section to three short lines: what hosts each part, that deployment
  was manual with no CI/CD, and a link to ADR-013.
- Removed the resource table, the redeploy commands and the production notes from the README.
  The details stay in ADR-013 in ARCHITECTURE.md.

**My decision:** Accepted – reason: the deployment section is now three lines, with the details in ADR-013.
---

## Entry 22: Screenshots of the live site

**Prompt (verbatim):**

> can you add somewhere screenshots of the live app site

**AI suggestion (summary):**
- Captured five screenshots from the live site with headless Edge, after waking the API so they
  show real data:
  - light and dark themes;
  - a "show hn" search;
  - Ask HN posts with the "Discussion" badge (no link);
  - a narrow-screen layout.
- **The first narrow-screen shot (390 px) came out cropped.** Re-capturing at 500 px gave an
  identical layout that fits fully, which showed the cropping was headless Chromium's minimum
  window width on Windows, not an app bug. The 500 px image is used. True 390 px phone rendering
  was not verified with this tool.
- Added a Screenshots section under the live-demo links in the README. The images are in
  `docs/screenshots/`.
- **Follow-up prompt (verbatim):** "don't put too many 1 or 2 are enough". Cut it to two: the main
  page, and the "ask hn" search showing the Discussion badge. The other three images were deleted.

**My decision:** Modified – reason: the AI captured five screenshots. I cut them to two (the main page and the Discussion badge).
---

## Entry 23: Removing unnecessary files

**Prompt (verbatim):**

> also can you remove if any files are unnecessary in github be careful cloning should work perfectly

**AI suggestion (summary):**
- Reviewed all 151 tracked files. Removed the Angular CLI template leftovers that nothing uses:
  `frontend/.vscode/` (3 editor config files) and the nested `frontend/.gitignore`.
- Moved the few frontend ignore rules the root `.gitignore` lacked into it. Checked that
  `node_modules`, `.angular`, `dist`, `bin` and `obj` are still ignored.
- Scanned for dead code: no unreferenced backend types (three extension-method classes are used
  through their methods), no unimported frontend files, and no unused constants on either side.
- Kept everything else, since each file is used by the build, tests, deployment or README.
- **Verified from a fresh clone before pushing:**
  - 146 backend tests and 83 frontend tests pass; lint, the format check and the build pass.
  - `git status` stays clean after install, test and build, so the ignore rules still work.
  - Both apps start, and a browser rendered search results through the dev proxy.

**My decision:** Accepted – reason: unused template files were removed, and a fresh clone still builds, tests and runs.

---

## Entry 24: Checking against the brief, and README additions

**Prompts (verbatim):**

> rechecking the assessment are we missing anything
>
> [pasted: the challenge brief]

> […]
> don't include local paths or directories anywhere
> yes include 1 and 2 add 5 th

**AI suggestion (summary):**
- Compared the repo with the brief and listed what could be added. The developer chose three:
  - **1:** a "Key prompts" section in the README, quoting prompts from this log, grouped as
    Planning, Coding, Debugging and performance, and Testing and quality.
  - **2:** Accepted / Modified / Rejected lists in the README, built only from what this log and
    the ADRs record. They include two of the AI's own suggestions that were dropped because the
    evidence showed they were wrong (Entries 6 and 10).
  - **5:** ADR-018, explaining minimal APIs instead of MVC controllers. No code changed.
- Checked ADR-018's claims against the code before committing. One claim was wrong: no unit test
  calls the endpoint method directly, so the ADR now says the endpoint is covered by the
  integration tests.
- Removed install-folder paths from the README and a folder reference from Entry 14.
- Fixed stale text: the ADR-013 index row and one line inside it still described GitHub Actions
  and README deploy commands, and the README gave the wrong number of log entries.

**My decision:** Accepted / Modified / Rejected – reason:

---

## Entry 25: Submission check, and what "integration test" means

**Prompts (verbatim):**

> okay now If I give this repository for AI review and ask to check against submission rules will it satisfy or is it still missing something

> okay did we add integration test?

> like integration in the sense front-end and backend combination

> is playwright integration test

**AI suggestion (summary):**
- Mapped each requirement in the brief to where it is met, and checked that the live site and API
  return 200.
- Named the main gap: every "My decision" field in this log, and four "Developer's rationale"
  lines in the ADRs, were still blank. Also mentioned an old commit, and the slow first visit on
  the free API plan.
- **Integration tests:** confirmed that `HackerNews.Api.IntegrationTests` runs the real API
  pipeline through `WebApplicationFactory` with only Hacker News faked. Found that ADR-012
  describes this slightly wrongly ("the HN source replaced by a stub").
- **Front end with back end:** confirmed that no automated test runs the Angular app against the
  real API. They were only checked together by hand. Offered three options: a contract test,
  a few Playwright smoke tests (recommended), or no change.
- **Playwright:** explained that it is normally called end-to-end testing, not integration
  testing, and that the `WebApplicationFactory` tests already meet the brief's "integration"
  requirement.
- The developer chose to leave it. No code changed.

**My decision:** Accepted / Modified / Rejected – reason:

---

## Entry 26: Filling in the decisions and rationales

**Prompts (verbatim):**

> Can you fill AI-LOG decisions and also 4 decisions you can ask questions if needed

> okay leave it ask those gaps which needs to be filled i

Answers to the AI's questions (verbatim option labels selected):

> ADR-005 (custom Polly pipeline): Understand + control
>
> ADR-007 (four layers): Production-style structure
>
> ADR-012 (no E2E): Both of the above
>
> ADR-013 (Static Web Apps + App Service): Independent deploys

**AI suggestion (summary):**
- Asked one question for each of the four ADRs, with options. The first time it asked, the
  developer interrupted to ask about integration tests (Entry 25).
- Wrote the four "Developer's rationale" lines from the answers.
- Drafted the 23 "My decision" verdicts from the choices recorded in each entry: 15 Accepted,
  7 Modified and 1 Rejected. This overrode the rule in Entry 2 that the AI never fills in
  decisions; the developer asked for it here.
- Changed this log's header and the README to say that the AI drafted the verdicts, instead of
  leaving the old wording that said the AI never fills them in.
- Asked the developer to read the verdicts, because they are written as the developer's own words.

**My decision:** Accepted / Modified / Rejected – reason:

---

## Entry 27: Rewriting git history

**Prompts (verbatim):**

> delete that old entry 24 in commit history

> okay then is it done everything from our end

> yes you can

("Entry 24" in the first prompt means an entry deleted from this log earlier, not the current
Entry 24.)

**AI suggestion (summary):**
- Found that the deleted entry existed in only one commit, and that the next commit's message
  mentioned it.
- Rewrote the three newest commits, keeping the same authors, dates and changes. The rewritten
  commit takes this log from the commit before it, and the next commit's message was reworded.
- Checked that the final files were identical to before, and searched every file in every commit
  to confirm the entry was gone.
- Force-pushed with `--force-with-lease`, so the push would fail if GitHub had anything
  unexpected, and then removed the old commits from the local repository.
- Explained that GitHub may still show the old commit to anyone with its direct link until
  GitHub cleans it up, and that GitHub Support can remove it sooner.
- Listed what is left for the developer: read the drafted verdicts, and prepare to explain the main
  decisions. Offered to log the exchanges after Entry 23, which became Entries 24 to 27.

**My decision:** Accepted / Modified / Rejected – reason:
