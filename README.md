# The Newest · Hacker News

A small, production-style app that lists the **newest Hacker News stories**. You can **search** titles
and **page** through results. Every story links to its article, and stories without a link (Ask HN,
for example) open their Hacker News discussion instead.

- **Front end:** Angular 21 (LTS). Standalone components, signals, zoneless change detection.
- **Back end:** ASP.NET Core on .NET 10 (LTS). Clean Architecture, dependency injection, HybridCache,
  Polly resilience. Unit and integration tests.

**Live demo:** https://delightful-glacier-03b108a0f.8.azurestaticapps.net
(API: https://hn-newest-stories-api-3s4ok.azurewebsites.net/api/stories)

> The API runs on Azure's **free** tier, which sleeps after about 20 minutes idle. If the first
> visit takes a few seconds, the API is starting up and refilling its cache. Later requests are fast.

### Screenshots

These were captured from the live site.

| Newest stories | Search, and stories without a link (**Discussion** badge) |
|---|---|
| ![Newest stories page](docs/screenshots/desktop-light.png) | ![Searching "ask hn": Ask HN posts link to their discussion and show a Discussion badge](docs/screenshots/discussion-badge.png) |

---

## Contents

0. [Screenshots](#screenshots)
1. [Features](#features)
2. [Architecture](#architecture)
3. [Run it locally](#run-it-locally)
4. [Run the tests](#run-the-tests)
5. [Configuration](#configuration)
6. [API reference](#api-reference)
7. [Key design decisions](#key-design-decisions)
8. [Deployment](#deployment)
9. [Troubleshooting](#troubleshooting)
10. [Working with AI](#working-with-ai)

---

## Features

| Requirement | How it's met |
|---|---|
| Show the newest stories | The API reads Hacker News's official `newstories` feed and returns the newest **200** (configurable up to 500), newest first. |
| Title and link for each story | The title is the link. The domain is shown beside it. |
| Stories with no link | They link to the HN discussion and show a **Discussion** badge. |
| Search | Type plain words; there's no special syntax. A story matches when its title contains **every** word, in any order, ignoring case. Partial words work too (`kube netw` finds "Kubernetes networking"). Search runs on the server across all cached stories, with a 300 ms debounce in the browser. |
| Paging | Server-side paging with 10, 20, 30 or 50 per page. Page buttons use the keyboard, and focus moves to the results after each page change. |
| Caching | Two layers: the id list (60 s) and each story (10 min). Concurrent requests for the same data share one fetch. The cache is warmed in the background at startup. |
| Tests | 146 .NET tests (unit + integration with `WebApplicationFactory`) and 83 Angular tests (Vitest). |

**Also included:**
- Loading skeletons, plus empty and error states with a Retry button.
- Light and dark themes.
- Accessibility to WCAG 2.1 AA.
- Shareable URLs (`?q=rust&page=2&size=50`) that work with the browser's back and forward buttons.

---

## Architecture

```mermaid
flowchart LR
    user([Browser])

    subgraph SWA["Azure Static Web Apps"]
        spa["Angular 21 SPA<br/>signals · URL state · HTTP error interceptor"]
    end

    subgraph AppService["Azure App Service (Linux, .NET 10)"]
        direction TB
        api["Api<br/>Minimal API · validation · ProblemDetails<br/>rate limiting · security headers · CORS"]
        app["Application<br/>GetNewestStoriesHandler · SearchTerms · PagedResult"]
        infra["Infrastructure<br/>NewestStoriesSource · CachingHackerNewsApiClient<br/>HybridCache · Polly pipeline · cache warm-up"]
        domain["Domain<br/>Story (invariants, safe URLs)"]
        api --> app --> domain
        infra --> app
        infra --> domain
    end

    hn[("Hacker News API<br/>hacker-news.firebaseio.com")]
    ai[("Application Insights")]

    user -- "loads the page" --> spa
    spa -- "GET /api/stories?page&pageSize&search" --> api
    infra -- "newstories.json, item/{id}.json" --> hn
    AppService -. "OpenTelemetry" .-> ai
```

**What happens on a request:**
1. Angular reads the page state from the URL.
2. It calls `GET /api/stories`. `switchMap` cancels a request that's already out of date.
3. The handler asks `INewestStoriesSource` for the cached snapshot.
4. That source gets the id list through the caching decorator: a hit, or one shared fetch.
5. It fetches any missing stories, at most 25 at a time.
6. The handler filters by search words, takes the requested page and maps it to DTOs.

**Layers:**
- Dependencies point inward: `Api → Application → Domain` and `Infrastructure → Application/Domain`.
- The Application layer knows nothing about HTTP, caching or Polly.

### Repository layout

```
├─ global.json                     .NET SDK and test-runner settings (applies to the whole repo)
├─ backend/
│  ├─ HackerNews.slnx              solution
│  ├─ src/
│  │  ├─ HackerNews.Domain         Story entity and its rules
│  │  ├─ HackerNews.Application    use case, search, paging, abstractions
│  │  ├─ HackerNews.Infrastructure HN client, cache decorator, resilience, warm-up, options
│  │  └─ HackerNews.Api            endpoints, error handling, security, composition root
│  └─ tests/                       Domain / Application / Infrastructure unit tests + Api integration tests
├─ frontend/                       Angular 21 app (src/app/core, src/app/features/stories)
└─ docs/
   ├─ ARCHITECTURE.md              17 architecture decision records (ADRs)
   ├─ PLAN.md                      implementation plan
   └─ AI-LOG.md                    every prompt given to the AI assistant, verbatim
```

---

## Run it locally

You need **two terminals**: one for the API and one for the Angular app. The commands are the same
on Windows, macOS and Linux.

### 1. Prerequisites

| Tool | Version | Check with | Download |
|---|---|---|---|
| **.NET SDK** | **10.0** (10.0.100 or newer) | `dotnet --list-sdks` | https://dotnet.microsoft.com/download/dotnet/10.0 |
| **Node.js** | **20.19+, 22.12+ or 24+** (the LTS installer is fine) | `node --version` | https://nodejs.org/en/download |
| npm | comes with Node.js | `npm --version` | installed with Node.js |
| Git | any recent | `git --version` | https://git-scm.com/downloads |
| Angular CLI | **no separate install needed** | – | installed into the project by `npm ci` |

- **.NET:** if you have a newer SDK (such as 11) but no .NET 10 SDK, also install the **.NET 10
  runtime** (the ASP.NET Core 10 runtime), because the projects target `net10.0`. It's on the same
  download page.
- **Angular:** the project carries its own Angular CLI (v21) as a dev dependency. `npm start`,
  `npm test` and `npm run build` use that copy, so a global `npm install -g @angular/cli` isn't
  needed, and a different global version won't interfere.
- **Optional editor:** [Visual Studio Code](https://code.visualstudio.com/download) with the
  C# Dev Kit and Angular Language Service extensions, or Visual Studio 2026 / JetBrains Rider.
- **Internet:** the API calls the public Hacker News API, so you need a connection. The tests don't.
- **Ports:** 5080 (API) and 4200 (Angular) must be free.
- **Accounts:** none needed, and no secrets or HTTPS certificates either.

#### Windows: command not recognised, or "running scripts is disabled"

**`'dotnet'`, `'node'` or `'npm' is not recognized`:** the install folder isn't on your PATH yet.
1. Close the terminal (and VS Code) and open a new one. Installers only update the PATH for
   terminals opened afterwards, so this fixes it most of the time.
2. If it still fails, add the folder by hand:
   1. Press **Win + R**, type `sysdm.cpl` and press **Enter**.
   2. Go to **Advanced → Environment Variables**.
   3. Under **User variables**, select **Path** → **Edit** → **New**, and add the folder that
      contains `dotnet.exe` or `node.exe`. That's the folder you chose during installation; the
      installers suggest a folder under Program Files.
   4. Click **OK** three times, then open a new terminal.
3. Check with `dotnet --list-sdks` and `node --version`.

**`npm.ps1 cannot be loaded because running scripts is disabled on this system`:** PowerShell's
execution policy blocks npm's PowerShell launcher. Fix it once for your user account:

```powershell
Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned
```

Answer **Y**, then open a new terminal. This allows scripts on your machine and signed scripts
from the internet, for your user only; it doesn't need administrator rights. If you'd rather not
change the policy, use **Command Prompt** instead of PowerShell, or type `npm.cmd` instead of `npm`
(for example `npm.cmd ci`).

### 2. Get the code

Open a terminal in the folder where you keep your projects, then:

```bash
git clone https://github.com/Pranavmerugu/hn-newest-stories.git
cd hn-newest-stories
```

The `hn-newest-stories` folder this creates is the **repository root**. Every command below starts
there. A new terminal opens in your home folder, so `cd` into the cloned folder first each time
you open one. In the examples, `<clone-folder>` stands for wherever you ran `git clone`.

### 3. Start the API (terminal 1)

```bash
cd <clone-folder>/hn-newest-stories
dotnet run --project backend/src/HackerNews.Api --launch-profile http
```

Wait for `Now listening on: http://localhost:5080`. The first run restores NuGet packages, which
takes about a minute.

Check it in a browser or with curl:
- http://localhost:5080/health → `Healthy`
- http://localhost:5080/api/stories?pageSize=3 → JSON with 3 stories

The API warms its cache at startup, so the first story request is fast after a few seconds.

> **Prefer an IDE?**
> 1. Open `backend/HackerNews.slnx` in Visual Studio 2026, JetBrains Rider, or VS Code with
>    C# Dev Kit.
> 2. Set **HackerNews.Api** as the startup project and pick the **http** launch profile.
> 3. Press **F5**. It's the same API on the same port, 5080.

### 4. Start the Angular app (terminal 2)

Open a **second** terminal and leave the API running in the first:

```bash
cd <clone-folder>/hn-newest-stories/frontend
npm ci
npm start
```

Wait for `Local: http://localhost:4200/` and open it. You should see the newest stories.

During development the Angular dev server forwards `/api/*` to `http://localhost:5080`
(`proxy.conf.json`), so there's no CORS to configure and both apps share one origin.

### 5. Stop

Press `Ctrl+C` in each terminal.

### Quick reference

Always `cd` into the cloned folder first. The commands use paths relative to it, so they fail
anywhere else.

| Task | Run from (`cd` here first) | Command |
|---|---|---|
| Start the API | `<clone-folder>/hn-newest-stories` | `dotnet run --project backend/src/HackerNews.Api --launch-profile http` |
| Back-end tests | `<clone-folder>/hn-newest-stories` | `dotnet test --solution backend/HackerNews.slnx` |
| Install front-end packages | `<clone-folder>/hn-newest-stories/frontend` | `npm ci` |
| Start the Angular app | `<clone-folder>/hn-newest-stories/frontend` | `npm start` → http://localhost:4200 |
| Front-end tests | `<clone-folder>/hn-newest-stories/frontend` | `npm test` |
| Lint / format check | `<clone-folder>/hn-newest-stories/frontend` | `npm run lint`, then `npm run format:check` |
| Production build | `<clone-folder>/hn-newest-stories/frontend` | `npm run build` |
| Check tool versions | anywhere | `dotnet --list-sdks`, `node --version`, `npm --version` |

---

## Run the tests

Run the tests from the **cloned folder**, as shown below: the back-end tests from
`<clone-folder>/hn-newest-stories` and the front-end tests from its `frontend` folder. Run from
anywhere else, they fail with confusing errors (see [Troubleshooting](#troubleshooting)).

You don't need to start either app. Stop the API first if it's running, because a running API
locks its build files.

### Back end: 146 tests

```bash
cd <clone-folder>/hn-newest-stories
dotnet test --solution backend/HackerNews.slnx
```

Expected end of output: `Test run summary: Passed!`, `total: 146`, `failed: 0`.

**Notes:**
- The tests use **xUnit v3** on **Microsoft.Testing.Platform** (selected in `global.json`). That's
  why the command takes `--solution`.
- The integration tests host the real API in memory with `WebApplicationFactory` and replace only
  the network with a fake Hacker News server. They need no internet and use no ports.
- Some error-path tests deliberately trigger 500 and 503 responses, so **JSON error logs in the
  output are expected**.

| Project | Tests | Covers |
|---|---|---|
| `HackerNews.Domain.Tests` | 26 | Story invariants and URL safety (http/https only, domain extraction) |
| `HackerNews.Application.Tests` | 36 | Search semantics, paging maths, handler behaviour |
| `HackerNews.Infrastructure.Tests` | 54 | HN client, caching decorator (TTL, stampede, null caching), Polly pipeline, mapper, options validation, warm-up |
| `HackerNews.Api.IntegrationTests` | 30 | JSON contract, validation (400), 503/500 ProblemDetails, CORS, caching, rate limiting (429), security headers, HSTS |

### Front end: 83 tests, lint and format

```bash
cd <clone-folder>/hn-newest-stories/frontend
npm ci              # skip if already installed
npm test            # Vitest, single run (use `npm run test:watch` while developing)
npm run lint        # ESLint (angular-eslint, template accessibility rules, no `any`)
npm run format:check
npm run build       # production build
```

Expected: `Test Files 13 passed`, `Tests 83 passed`, `All files pass linting.` and
`All matched files use Prettier code style!`

The tests cover the API service, the HTTP error interceptor, URL ↔ query parsing, paging maths,
every component, and the full page flow with `RouterTestingHarness`: debounce, paging, focus
handling, back/forward, the empty state, an out-of-range page, and error then retry.

---

## Configuration

Back-end settings live in `backend/src/HackerNews.Api/appsettings.json`.
- **Validated at startup:** an invalid value stops the app with a clear message instead of failing
  later on a user's request.
- **Environment variables override the file,** using `__` for nesting
  (e.g. `HackerNews__MaxStories=500`). That's how Azure App Service settings are applied.

To try a setting locally, set the variable in the API's terminal before `dotnet run`. It lasts
until that terminal is closed:

| Shell | Command |
|---|---|
| PowerShell | `$env:HackerNews__MaxStories = "500"` |
| Command Prompt | `set HackerNews__MaxStories=500` |
| macOS / Linux / Git Bash | `export HackerNews__MaxStories=500` |

| Setting | Default | Meaning |
|---|---|---|
| `HackerNews:MaxStories` | 200 | How many of the newest stories to load (1–500) |
| `HackerNews:MaxDegreeOfParallelism` | 25 | Concurrent item requests to HN |
| `HackerNews:IdsCacheDuration` / `ItemCacheDuration` | 1 min / 10 min | Cache lifetimes |
| `HackerNews:WarmUpOnStartup` | true | Fill the cache in the background at startup |
| `HackerNews:Resilience:*` | see file | Timeouts, retries, circuit breaker |
| `Cors:AllowedOrigins` | `[]` (dev: `http://localhost:4200`) | Front-end origins allowed to call the API |
| `RateLimiting:PermitLimit` / `Window` | 120 / 1 min | Requests per client IP per window |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | not set | When set, sends OpenTelemetry traces, metrics and logs to Azure Monitor |

The front end's API URL is in `frontend/src/environments/`:
- Empty in development, which uses the proxy.
- The App Service URL in production.

---

## API reference

### `GET /api/stories`

| Query parameter | Default | Rules |
|---|---|---|
| `page` | 1 | 1–10000 |
| `pageSize` | 20 | 1–50 |
| `search` | none | at most 100 characters; plain words (see [Features](#features)) |

```json
{
  "items": [
    {
      "id": 42,
      "title": "Show HN: …",
      "url": "https://example.com/post",
      "domain": "example.com",
      "hnUrl": "https://news.ycombinator.com/item?id=42",
      "author": "pg",
      "score": 10,
      "commentCount": 3,
      "publishedAt": "2026-12-07T10:00:00+00:00"
    }
  ],
  "page": 1, "pageSize": 20, "totalCount": 137, "totalPages": 7
}
```

- `url` and `domain` are `null` for text posts; `hnUrl` is always present.
- **Errors** use RFC 9457 `application/problem+json` and include a `traceId`:
  - **400:** invalid parameters, with per-field errors.
  - **429:** rate limited, with `Retry-After`.
  - **503:** Hacker News unreachable and nothing cached, with `Retry-After`.
  - **500:** an unexpected error, with no internal details.
- A page past the end returns 200 with empty `items` and the real `totalPages`, so the UI can offer
  "go to last page".

### Other endpoints

- `GET /health`: health check (not rate limited).
- `GET /openapi/v1.json`: OpenAPI document (Development only).

---

## Key design decisions

The full reasoning, with the alternatives considered, is in
[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md). The short version:

- **Search and paging on the server** over a cached snapshot. Payloads stay small, search covers
  every cached story, and the rules live in testable C#.
- **HybridCache** has built-in stampede protection: concurrent misses share one fetch.
- **Split cache lifetimes:** the id list changes every minute but a story rarely changes, so a
  refresh only fetches the handful of new stories.
- **Bounded parallelism (25) and partial results:** one bad item never blanks the page. Measured
  cold load: 7.8 s at 10 → 3.7 s at 25. The startup warm-up hides it, and the first user request
  takes about 100 ms.
- **Custom Polly v8 pipeline**, outermost first: total timeout → retry with backoff and jitter →
  circuit breaker → per-attempt timeout.
- **Clean Architecture** with hand-written query handlers (no MediatR). The boundaries are enforced
  by the compiler.
- **Minimal APIs, not controllers:** two routes don't need controller ceremony, and route groups,
  .NET 10 validation, rate limiting and OpenAPI all work without MVC (ADR-018).
- **Errors:** a chain of `IExceptionHandler`s producing ProblemDetails with trace ids. Exception
  details never reach clients.
- **Security:**
  - Input validation, a CORS allow-list and per-IP rate limiting.
  - Security headers (and a strict CSP on the front end), HSTS, and HTTPS only.
  - Only http/https story URLs are accepted.
- **Observability:**
  - Source-generated structured logs (`[LoggerMessage]`): JSON in production, one line per request.
  - OpenTelemetry to Application Insights.
  - Front-end errors are logged once, with the server's trace id, by an HTTP interceptor.
- **Angular:**
  - Signals for state, with the URL as the single source of truth.
  - RxJS only for debounce and cancelling stale requests.
  - OnPush everywhere, strict TypeScript and templates, ESLint and Prettier.

---

## Deployment

The live demo runs on Azure's free tiers:
- **Angular app:** Azure Static Web Apps.
- **API:** Azure App Service (Linux, .NET 10).
- **Monitoring:** Application Insights.

Both apps were deployed manually with the Azure CLI. There's no CI/CD pipeline, because the brief
doesn't ask for one. Details are in [ADR-013](docs/ARCHITECTURE.md).

---

## Troubleshooting

| Symptom | Fix |
|---|---|
| `'dotnet'`, `'node'` or `'npm' is not recognized` (Windows) | Open a **new** terminal after installing. If it still fails, add the install folder to your PATH: see [Windows setup](#windows-command-not-recognised-or-running-scripts-is-disabled). |
| `npm.ps1 cannot be loaded because running scripts is disabled` (Windows PowerShell) | Run `Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned` once, or use Command Prompt or `npm.cmd`: see [Windows setup](#windows-command-not-recognised-or-running-scripts-is-disabled). |
| `dotnet test` fails with `MSB1001: Unknown switch` | You're not in the cloned folder, so .NET can't find the repo's `global.json` (which turns on the test runner that `--solution` needs). `cd <clone-folder>/hn-newest-stories` and run it again. |
| `The provided file path does not exist: backend/src/HackerNews.Api`, `npm error code ENOENT … package.json`, or `npm ci` says it needs an existing `package-lock.json` | You're in the wrong folder. `cd` into the cloned `hn-newest-stories` folder (or its `frontend` folder for npm) first. |
| `The framework 'Microsoft.AspNetCore.App', version '10.0.x' was not found` | Install the .NET 10 runtime (or SDK): see Prerequisites. |
| `A compatible .NET SDK was not found` / `global.json` errors | Install a .NET 10 SDK (10.0.100 or newer). |
| `Address already in use` on 5080 or 4200 | Stop whatever is using the port, or run `npm start -- --port 4300`. The API's port is in `backend/src/HackerNews.Api/Properties/launchSettings.json`; if you change it, update `frontend/proxy.conf.json` too. |
| The page shows "We couldn't reach the server" | The API isn't running. Start it first (step 3). |
| The page shows "Hacker News is temporarily unavailable" | The API can't reach `hacker-news.firebaseio.com`. Check your internet connection or proxy settings, then press Retry. |
| "You're going a little fast" | You hit the rate limit (120 requests a minute per IP). Wait a minute. |
| `npm ci` warns about engines | Use Node 20.19+, 22.12+ or 24+. |
| `npm ci` prints `npm warn install-scripts … msgpackr-extract` | Harmless. Recent npm versions skip some packages' install scripts until you approve them, and this optional native speed-up has a JavaScript fallback. Install, build and tests all work without it. |
| Error logs while the back-end tests run | Expected: some tests deliberately trigger 500 and 503 responses. Look for `failed: 0`. |

---

## Working with AI

This project was built with an AI coding assistant (Claude Code) acting as a pair programmer. I set
the direction, made the decisions and reviewed the work. My prompts are recorded **word for word**
in [docs/AI-LOG.md](docs/AI-LOG.md) (26 entries); personal details and omitted text are marked.
Each entry has a summary of what the AI suggested and a **"My decision: Accepted / Modified /
Rejected"** verdict. The AI drafted the verdicts for Entries 1–23 at my request, from the choices
recorded in each entry; I filled in the later ones myself.

### How the work was structured

1. **Phase 0, interview and decisions.** The AI asked about each significant choice and listed
   options with a recommendation. My answers became the ADRs in
   [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).
2. **Phase 1, plan.** A file-by-file plan ([docs/PLAN.md](docs/PLAN.md)), which I approved with
   changes.
3. **Phase 2, small increments.** Each increment was built and tested before moving on. The rule
   was never to move on while tests were failing.

### Key prompts

Quoted exactly as typed; the full list is in the log.

**Planning**
- "Don't jump in and start developing give me plan" (Entry 1)
- "PHASE 0 – Before writing any code, interview me. Ask 8–12 architecture questions ONE GROUP AT A
  TIME and wait for my answers." (Entry 2, excerpt)
- "use v21 because I want strict LTS" (Entry 5)
- "or else complete development and testing once done we will talk about github and azure"
  (Entry 7)

**Coding**
- "use proper logging and exception handling and configuration mechanism to industry standards"
  (Entry 8)
- "don't hardcode the values use constants file or struct file and refer it" (Entry 8)
- "keep only author and domain drop others as they are not needed" (Entry 11)
- "I don't think we need author filter as there are no repetitive authors but search should search
  for exact titles and also for wildcards" (Entry 12)
- "should give the per page option at the top beside showing 1-20" (Entry 16)

**Debugging and performance**
- "do you have github credentials or repo or should I give it I have turned off smart app control"
  (Entry 6)
- "did you implement pagination or not" and "for A can the interviewer run in their local easily"
  (Entry 9)
- "is the search happening from front-end or is it happening from all 500 stories" (Entry 13)

**Testing and quality**
- "After each increment, run the build and tests and show me the results. Do not move on while
  tests are failing." (Entry 2, excerpt)
- "Did our app have following things 1)Solid principles 2)Design patterns as per need …" followed
  by "yes fix them" (Entry 15)
- "yes write the detailed readme and steps to run locally should work perfectly in the first run
  along with tests" (Entry 19)

### Accepted, modified and rejected

**Accepted** (taken as the AI proposed):
- Server-side search and paging, HybridCache with split lifetimes, bounded parallel fetching with
  partial results, the paged response with ProblemDetails, .NET 10, signals with URL state, the
  editorial dense-list UI and the test stack (Entry 3).
- Parallelism 25 plus a startup cache warm-up, chosen from four measured options (Entry 9).
- The fixes for the four gaps found in the standards review (Entry 15).
- Keeping the story title as the link instead of adding a separate button (Entry 13).

**Modified** (kept the idea, changed the result):
- The three-project backend from the first plan became four Clean Architecture layers
  (Entries 1 and 3).
- The plan was approved with changes: Angular 21 LTS instead of 22, and a find/filter split for
  search (Entry 5). The author filter was later removed and search became plain-word matching
  (Entry 12).
- Story metadata: the AI recommended keeping points, time, author and comments. I kept the domain
  only (Entries 11 and 12).
- Five screenshots cut to two, and the README's deployment section cut to three lines
  (Entries 21 and 22).

**Rejected:** the table below lists where I overrode the AI's recommendation. Two further times
the AI's own suggestion was dropped because the evidence showed it was wrong:
- A `UseAppHost=false` workaround for Smart App Control. The Code Integrity log showed that DLLs
  were blocked too, so it was reverted (Entry 6).
- Two guesses at a fake-timer fix for a failing debounce test. A run with real timers proved the
  component was correct and the test was the problem (Entry 10).

My own verdict on each exchange is in the "My decision" field of each AI-LOG entry.

### Where I chose differently from the AI's recommendation

| Topic | AI recommended | I chose | Why it matters |
|---|---|---|---|
| Solution layout | Three projects | **Clean Architecture, four layers** | Compiler-enforced boundaries (ADR-007) |
| Resilience | `AddStandardResilienceHandler()` | **A custom Polly v8 pipeline** | Every strategy and its order is explicit (ADR-005) |
| Use-case dispatch | Plain services | **Hand-rolled query handlers** | One class per use case, no MediatR licensing (ADR-008) |
| E2E tests | A few Playwright smoke tests | **None; DOM-level component and routing tests** | ADR-012 |
| Hosting | One App Service serving both apps | **Static Web Apps + App Service** | ADR-013 |
| Story metadata | Keep score, time, author and comments | **Title, link and domain only** | The brief only asks for title and link |
| CI | Keep the passing build/test workflow | **No CI/CD** | Not required by the brief |
| API plan | B1 (always warm) | **F1 Free** | Cost; cold starts accepted |

### What the AI caught or measured

- **A slow cold start:** measured at 7.8 s. Raising parallelism to 25 and adding a startup cache
  warm-up brought the first request down to about 100 ms (Entry 9).
- **Gaps against my standards checklist:** no rate limiting, security headers, HTTP interceptor or
  ESLint. All four were fixed with tests (Entry 15).
- **Environment problems:** a Windows Smart App Control block, a test-runner incompatibility, a
  Node 26 `localStorage` quirk in tests, and a CI working-directory bug.
- **Deployment problems:** a zero-quota Azure region, and a CSP that would have blocked Angular's
  inline critical CSS (Entry 18).

### How I kept control

- I made the decisions (see the table above and the AI-LOG decision fields). Where I chose
  against the AI's recommendation, the ADR has a "Developer's rationale" line for my own reasoning.
- I also changed scope during review. I removed the author filter I'd first asked for (authors
  rarely repeat among the newest stories) and replaced it with plain-word search (ADR-014).
- Nothing moved on without a green build and green tests.
- Credentials (GitHub, Azure) were entered by me in separate sign-in windows; the AI never saw them.
- Personal data was removed from the log.
