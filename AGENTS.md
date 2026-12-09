# http-dotnet — working in this repo

ASP.NET Core building blocks — request/response abstractions, exception handling, ProblemDetails, OpenAPI, API versioning, forwarded headers and Serilog request logging — each scoped to a single concern and shipped independently on NuGet under `JorgeCostaMacia.Http.*`. Part of the `JorgeCostaMacia.*` family, on top of the **ddd-dotnet** foundation (consumed as published NuGet packages). An independent project, not affiliated with Microsoft or the ASP.NET Core project.

## Features start with a plan

Every `feat` and every breaking change starts with an OpenSpec change (`/create-plan` or `/openspec-propose`): specs and a `plan.md`, which a person approves before any code. Each run of `/implement-plan-phase` or `/openspec-apply-change` implements one phase in its own pull request, and the last phase archives the change. Fixes, chores and dependency updates do not need a plan. OpenSpec's skills live on each machine, not in the repository: on a new machine, run `openspec init --tools claude --scope global` once, and `openspec update` after each CLI update.

## Layout

- `src/<Package>/` — one package per folder. `test/<Package>.Tests/` — its tests. `assets/` — icons + social preview.
- **3-tier `Directory.Build.props`**: **root** (repo identity — Authors / Company / Copyright / Repository — + the single lockstep `VersionPrefix`; TFMs `net10.0;net11.0`; ImplicitUsings, Nullable, AnalysisLevel, EnforceCodeStyleInBuild, TreatWarningsAsErrors, the NuGet audit; `IsPackable` false by default) → **`src/`** (`IsPackable` true, package-output: icon / readme / license, SourceLink, symbols, `GenerateDocumentationFile`, pack of LICENSE/COPYRIGHT/icon/README) → **`test/`** (test settings). Each `src` csproj declares **only** `Description` / `PackageTags`; everything else is inherited (don't restate it). The one exception is the target of `Http.OpenApi` that removes the XML comment generator of `Microsoft.AspNetCore.OpenApi`: this library never calls `AddOpenApi`, so the code it generates would ship and never run.

## Targets & stack

- TFMs: **`net10.0;net11.0`**, the .NET versions that Microsoft supports, built from the same source and declared once in the root props. **No per-TFM conditional** (`#if NET11_0_OR_GREATER`): add one only when an API of the newer runtime is worth it, and say why. **No per-package override** of the TFMs. **Each target references the packages of its own .NET**: the `Microsoft.AspNetCore.*` and `Microsoft.Extensions.*` packages and `Serilog.AspNetCore` are 10.x for `net10.0` and 11.x for `net11.0`, so each build compiles and tests against what an application on that .NET loads. The versions of `Directory.Packages.props` are those of the newest target, and the 10.x ones are in its `Condition="'$(TargetFramework)' == 'net10.0'"` block, which goes when `net10.0` goes; a package in it is in both blocks. Dependabot proposes no major of them: a new major comes with its new target. `Microsoft.AspNetCore.OpenApi` 11 brings `Microsoft.OpenApi` 3, whose types `Http.OpenApi` uses.
- ASP.NET Core deps via **`<FrameworkReference Include="Microsoft.AspNetCore.App" />`** (not the metapackage), so packages stay framework-aligned without pinning a runtime version.
- Tests: **xUnit v4 (the `xunit.v3` package, 4.x) on Microsoft.Testing.Platform v2 (MTP)** — test projects are `OutputType=Exe`, `dotnet test` runs MTP because the root **`global.json`** opts in, and `xunit.runner.visualstudio` is referenced for IDE discovery, as `testing-dotnet` sets up. Running them needs the **.NET 11 SDK**, which builds both targets, and the **.NET 10 runtime** for the `net10.0` run.
- Source is **UTF-8 without BOM** (`.editorconfig` `charset = utf-8`). camelCase locals, PascalCase types, I-prefixed interfaces. Copyright year stays **2023** (deliberate — don't bump).
- **Explicit types everywhere — spell the type out.** Never `var`, never target-typed `new()`, never collection expressions `[]`: write `new Foo(...)`, `new byte[] { ... }`, `new List<T> { ... }`, `Array.Empty<T>()`. The `.editorconfig` sets all three to explicit, but only `var` is analyzer-enforced — the analyzer never reports the implicit forms. The build (`dotnet-build-nuget` from github-workflows) guards target-typed `new(` and implicit `new[]` with a **grep step** that fails the build, and collection expressions `[…]` with a second one (`code-style-dotnet`'s pattern: attributes, indexers, array types and list patterns never match it). Do not introduce any of them. Lists follow the 120-column rule of `code-style-dotnet` — declarations and constructions vertical, long calls and comments wrapped. No primary constructors on classes; a positional record stays where its generated properties are the point (a JSON-bound request body). Full ruleset in `.editorconfig`, shared with the other JorgeCostaMacia.* repos except the comments that name this repo's types and the analyzer suppressions that only this repo needs (CA1724, for `ProblemDetails`).

## Dependencies — two kinds

- **Cross-repo, on ddd-dotnet** (e.g. `Http.Exception` → `JorgeCostaMacia.DDD.Exception`): these are **`PackageReference` to the published ddd-dotnet packages**, version-pinned centrally in `Directory.Packages.props` at the lowest version whose behavior the code uses (DDD.Exception 12, for the `Type.Name` rule of `aggregateType`); an application raises it through its own reference. A major of DDD.Exception is a major here too, so Dependabot proposes none: it comes by hand as a breaking change. ddd-dotnet is a separate repo — never `ProjectReference` across repos. (The logging packages depend on the public `Serilog` / `Serilog.AspNetCore`, not on `JorgeCostaMacia.Serilog`.)
- **Intra-repo, between `Http.*` packages** (e.g. `Http.ProblemDetails` → `Http`): **`ProjectReference`**. `dotnet pack` turns each `ProjectReference` into a NuGet `<dependency>` at the sibling's version, so the graph still ships in the nuspec — but you build against local source and **release everything together** (no phased, tier-by-tier publishing). Don't reintroduce `PackageReference` between same-repo packages.

## Dependencies — Central Package Management

Third-party **and** the cross-repo ddd-dotnet package versions are centralized in **`Directory.Packages.props`** (`ManagePackageVersionsCentrally=true`): add or bump them **there** as `<PackageVersion>`, and reference packages in csproj **without** a `Version`. (Intra-repo `Http.*` deps are `ProjectReference`, not packages — so CPM doesn't manage them.)

**The strict gates are on**: `TreatWarningsAsErrors` and the NuGet vulnerability audit on every restore (direct and transitive, every severity), so any warning — an advisory included — fails the build. The fix is a version bump or a transitive override in CPM, never `NoWarn`. A third-party version lands once it is three days old, a security fix the day it ships (see `build-dotnet`). The root `nuget.config` clears every inherited source and keeps nuget.org alone: this library consumes nothing else, and an inherited second source would raise `NU1507`. It is **deny-read** for agents — hand changes to it to the user.

## Versioning — lockstep

A single **`<VersionPrefix>`** lives in the **root `Directory.Build.props`**: all packages and their intra-repo cross-deps move together, and release-please bumps it (see below), never a person. Never put `VersionPrefix` back in individual csproj.

## CI / publishing

The workflows call the reusable ones of [github-workflows](https://github.com/JorgeCostaMacia/github-workflows) (`@v4`). `pull-request.yml` checks the title and the description of every pull request to `main` and to `release/<major>.x` with `github-pull-request` (a Conventional Commit title, and a breaking change marked in both), again on every edit. `pull-request-code.yml` runs `dotnet-build-nuget` (the explicit-types and collection-expression greps, build, the `dotnet format` check, test, pack — no publish) only when the code changes. `release.yml` runs on each push to `main` and to `release/<major>.x`: `github-release-please` keeps the release pull request up to date with the token of the App `jorgecostamacia-release` (environment `release`), so the release pull request runs its checks; then `dotnet-build-nuget` builds again, from the commit of the release when the run created one, and the `publish` job pushes the `nuget` artifact to nuget.org with Trusted Publishing (`NuGet/login`, OIDC). A merge that makes no release publishes the prerelease `X.Y.Z-dev.<run>`; the merge of the release pull request creates the tag `vX.Y.Z` and its GitHub Release, and publishes `X.Y.Z`. The publish job stays here because the nuget.org policy names this repo's `release.yml`. It runs in the **`nuget` environment**: it accepts only `main` and `release/*.x`, each publish shows under Deployments, and the nuget.org Trusted Publishing policy names it, so a token minted outside it cannot publish. Merging is the approval to publish: the environment asks for no second one.

The actions that `release.yml` uses directly (`actions/download-artifact`, `NuGet/login`) are pinned by commit SHA, with the version as a comment, and the repository setting requires it. `.github/dependabot.yml` proposes the updates of the actions (`ci(deps)`) and of `Directory.Packages.props` (`fix(deps)`, which reaches consumers, so it makes a release) to `main`, with a 3-day wait, like the package age of `build-dotnet`. The packages that only the tests use (`xunit*`, `Microsoft.AspNetCore.TestHost`) come in a pull request of their own, retitled `build(deps)`, which makes no release, before the merge.

## Branching & releases — git-workflow

This repository follows the **`git-workflow` skill** of [agent-harness](https://github.com/JorgeCostaMacia/agent-harness) for every branch, pull request, release and tag — never improvise. Every change enters `main` through a pull request, squashed; nothing is committed to it directly, and the ruleset of `main` enforces it.

- A change → a branch from `main` with a flat name (`<name>-<YYYYMMDDHHmm>`) → a pull request to `main` whose title is a Conventional Commit, because the squash turns it into the commit on `main`. The title sets the version: a breaking change is a major, a `feat` a minor, a `fix`, `perf` or `revert` a patch, and the other types make no release.
- Release → release-please keeps the pull request `chore(main): release X.Y.Z`, with the bump of the **single** `VersionPrefix` in the root `Directory.Build.props` (all packages version in lockstep) and the `CHANGELOG.md` entry. The person merges it when they want a release; the run creates the tag and the Release and publishes the packages. Nobody bumps the version by hand.
- A fix for an old major → `release/<major>.x`, as `git-workflow` says.
- The agent never pushes to `main`, never merges a pull request unless the person asks for that merge, never creates a tag, and gives the person the push command when a push is denied.

## Git etiquette

- Commit under **your own identity** — don't hardcode anyone's name/email.
- Keep history clean — **no** `Co-Authored-By` / AI-assistant trailers in commits or messages.
- Commit messages and pull request titles follow the `git-commit` skill (Conventional Commits).
- Permissions: `.claude/settings.json` is a copy of [agent-settings](https://github.com/JorgeCostaMacia/agent-settings). It asks before a push, so the agent does every local step and gives the person the push command.

## Relevant skills

Skills that apply to this repo — let them trigger, or invoke explicitly. The first group is from `jorgecostamacia-code-skills` ([code-harness](https://github.com/JorgeCostaMacia/code-harness): each `-dotnet` skill brings the generic one it realizes) and `jorgecostamacia-agent-skills` ([agent-harness](https://github.com/JorgeCostaMacia/agent-harness): git, planning and writing); the rest from `dotnet-agent-skills` (the `dotnet/skills` marketplace).

A skill listed here but missing on this machine is one command away: `claude plugin marketplace add JorgeCostaMacia/code-harness` (or `JorgeCostaMacia/agent-harness`, `dotnet/skills`) once, then `claude plugin install <plugin>@<marketplace>` (for example `dotnet@jorgecostamacia-code-skills`, `git@jorgecostamacia-agent-skills`).

- **`validation-dotnet`** — the boundary side of the validation spec: request validators via standard FluentValidation DI, and the family `ValidationException` failure list that **`Http.ProblemDetails` renders as per-field errors** — read it before touching exception handling or ProblemDetails.
- **`ddd-dotnet`** (with **`ddd`**) — the exception family this repo translates to HTTP: typed `NotFound` / `Exist` / `Validation` exceptions with their fixed UUIDv7 codes.
- **`logging-dotnet`** (with **`logging`**) — the logging style the `Http.Serilog` and `Http.Exception.Serilog` packages implement: fixed messages ("RequestEnd", "RequestFail"), every variable value through the log context, correlation in every scope.
- **`code-style-dotnet`** — how the C# is written: explicit types, the 120-column width with declarations and constructions vertical, comments wrapped too, the gates.
- **`build-dotnet`** — the three-tier `Directory.Build.props`, the single `VersionPrefix`, CPM, the three-day package age, the NuGet audit as a build gate, the library's packing metadata, and the `nuget.config` base.
- **`testing-dotnet`** (with **`testing`**) — xUnit v4 (the `xunit.v3` package) on Microsoft.Testing.Platform, the test project layout, the `TestServer` host suites with hand-written fakes.
- **`clean-architecture-dotnet`** (with **`clean-architecture`**) / **`solid`** — these packages are the Presentation-side toolkit (thin delivery, transport mapping at the boundary) a host composes; design review of the public surface (middleware, `Use`/`Add` extensions, handlers).
- **`git-workflow`** — all branch, pull request, release and tag work (see *Branching & releases* above).
- **`git-commit`** / **`create-pull-request`** — commit messages and pull request bodies.
- **`markdown`** — how every `.md` here is written, the package READMEs included: one paragraph per line, never wrapped by hand.
- **`dotnet-aspnetcore`** — the core domain here (Minimal APIs, middleware, ProblemDetails, OpenAPI, exception handling, API versioning).
- **`dotnet-webapi`** — HTTP endpoint semantics, OpenAPI metadata, and error-handling shape for the Minimal-API surface these packages support.
- **`dotnet`** — C# language server + general .NET development.
- **`dotnet-msbuild`** — `Directory.Build.props`, project-file quality/review, Central Package Management, build perf.
- **`dotnet-nuget`** — dependency management and package modernization.
- **`dotnet-test`** / **`dotnet-test-migration`** — running/generating tests; the xUnit.v3 / MTP setup.
- **`dotnet-upgrade`** — migrating across target-framework versions.

Not relevant to this repo (skip): `dotnet-ai`, `dotnet-maui`, `dotnet-blazor`, `dotnet-data`, `dotnet-template-engine`, `dotnet11`, `dotnet-diag`, `dotnet-advanced`.

## Build & test

```bash
dotnet format http-dotnet.slnx                  # apply .editorconfig (using order, whitespace) — run before committing
dotnet build  http-dotnet.slnx -c Release
dotnet test   http-dotnet.slnx -c Release       # MTP v2 via global.json (needs the .NET 11 SDK and the .NET 10 runtime); --logger is VSTest-only (MTP0001)
dotnet pack   http-dotnet.slnx -c Release        # packs all packable; tests are IsPackable=false
```

Run **`dotnet format` before committing** — it applies the `.editorconfig` (using ordering, whitespace, line endings), the CLI equivalent of Visual Studio's *Code Cleanup*, and it is the normalizer for a `.cs` a shell tool wrote with LF. The build checks it with `--verify-no-changes`: the solution is clean, so the check only ever fails on what the push itself brought. `.gitattributes` checks `*.cs` out as CRLF (`eol=crlf`), so the Linux runner sees what the `.editorconfig` requires.
