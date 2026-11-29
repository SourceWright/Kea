# Roadmap

The times assume 1 full-time developer who runs several coding agents in parallel. For a side project, multiply
them by 2 to 3. Measure the real pace in phases 0 and 1, then plan again.

## Position

| | Passenger | Kea |
|---|---|---|
| Main user | A human in a desktop IDE, with agents as guests | Agents first, humans as reviewers |
| Shape | A full IDE. Agents get the same IDE without a window. | A light headless engine beside any IDE or agent |
| Scale | 1 IDE for each agent | Many agents on 1 shared engine and snapshot |
| Main values | Debugger, profiler, Hot Reload, XAML, Godot | Speed at scale, verification, verifiable C#, code mode, cross-repo knowledge, full-state recording |

Compare each Kea release with Passenger's latest release. If Passenger adds a Kea feature, move the effort to the
next difference.

## Rules for every phase

- A release must not be slower than the previous release.
- A new feature must improve the eval results or a benchmark. If it does not, it does not ship.
- A feature for humans is tested with humans, for example a study of review time.

## Features for big companies

These 8 features give big companies a reason to adopt Kea, partner with it or buy it.

| Feature | Phase | Who wants it, and why |
|---|---|---|
| ROI meter | 1 | Agent platforms: it proves the saving with their own numbers. |
| Standard tool schema | 1–2 | Platforms and tool makers: an open standard, with Kea as its reference implementation. |
| GitHub integration with SARIF | 3 | Microsoft and GitHub: Kea reaches users through GitHub itself. |
| Kea Gym | 3 | AI labs: verifiable .NET training and test environments are rare. |
| Verifiable C# | 4 | Microsoft and enterprises: C# that agents write and a tool can check, with no new language to learn. |
| AI provenance in the SBOM | 5 | Enterprises in the EU: an audit trail of agent-written code for the Cyber Resilience Act. |
| NuGet vulnerability reachability | 6 | Security companies and enterprises: fewer false alerts, and function-level reachability is a gap for .NET. |
| Verified modernization | 6 | Microsoft and enterprises: migrations with proof that the behavior stays the same. |

## Phase 0: Foundations (1 week)

- [ ] Check the Kea name: domain, GitHub organization, EUIPO and USPTO trademarks.
- [x] Repository, Apache 2.0 license, CI, contribution guide.
- [ ] A CLA (contributor license agreement), before the first outside pull request.
- [x] Solution layout: `Kea.Engine`, `Kea.Index`, `Kea.Scripting`, `Kea.Mcp`, `Kea.Cli`, the benchmark and eval tools, tests.
- [x] Benchmark harness, with the plain Roslyn baseline for the `pr` tier.
- [ ] Verify the `nightly` tier on CI (`eshop`, `nopcommerce`, `orchardcore`, `roslyn`).
- [x] Eval harness: task format, validation, answer scoring, Claude Code runner.
- [ ] 20 to 50 eval tasks over all categories (3 `query` tasks exist).
- [ ] Baseline: run the evals with the `files` and `passenger` tool sets and record the results.

**Done when:** CI runs the benchmarks for each pull request and the evals each night, and the baseline numbers are recorded.

The OpenTelemetry trace for each tool call moves to phase 1, because it needs the first MCP tool.

## Phase 1: Fast engine and code mode (3–4 weeks), v0.1

- Engine process with `MSBuildWorkspace` and its BuildHost, a file watcher and incremental updates.
- Own on-disk index: SQLite, memory-mapped files, a trigram index for text search.
- Stable symbol IDs in all tool input and output.
- Queries: find symbol, go to definition, find usages, call hierarchy, type hierarchy, outline, diagnostics.
- A token budget for each tool, and a handle for the rest of a long answer.
- Untrusted-content tags on text from the repository.
- Code mode for queries: read-only C# scripts in a separate process, with limits for time, memory, files and network.
- MCP server, with an OpenTelemetry trace for each tool call. Install with `dotnet tool install`.
- **ROI meter:** the eval runner runs each task with and without Kea, and reports the difference in tokens, cost,
  time and success. A user can run the same comparison on their own tasks.
- **Standard tool schema, draft 0.1:** an open specification of the code-intelligence tools over MCP (names,
  inputs, outputs, symbol IDs, token budgets), published in `docs/spec/`.

**Done when:**
- `dotnet/roslyn` opens warm in less than 3 s, and find usages takes less than 100 ms.
- Query tasks use at least 50% fewer tokens than the baseline.
- The ROI meter report shows the difference for each eval task.

## Phase 2: Safe changes (4–5 weeks), v0.2

- Structural edits by symbol, plus the Roslyn and Roslynator refactorings and the formatter.
- Virtual forks: compile and test a change in memory.
- An incremental compile after each edit. The agent gets only the new diagnostics.
- Build, test run and test impact analysis from Coverlet data.
- **Task localization:** for an issue text or a failing test, Kea ranks the methods to change. It combines semantic
  search, the call graph, and the coverage of failing and passing tests (spectrum-based fault localization). Agents
  often fail because they change the wrong code early in a task.
- Codemods through code mode: a change set goes through a virtual fork and verification before Kea writes it.
- A checkpoint for each agent task, and undo of the full task.
- **Machine-readable errors:** each diagnostic from the compiler, the analyzers and the tests goes to the agent as a
  JSON object: rule ID, stable symbol ID, location, evidence, fixes written as edits by symbol ID, and a `verify`
  command that checks the fix. Humans still get the usual 1-line text.
- **Standard tool schema, version 1.0:** the schema adds the edit and verification tools and the error format, and
  conformance tests check that a server follows the schema.

**Done when:**
- A typical edit is verified in less than 10 s in a solution with 50 projects.
- 5 virtual forks use less than 2 times the memory of 1 fork.
- A codemod changes 1,000 files, and the build and tests stay green.
- For at least 70% of the `bugfix` eval tasks, the method that the real fix changes is in Kea's top 5 locations.
- Agents fix the compile errors in the eval tasks with fewer tokens when they apply the returned edits than when
  they read plain compiler text.
- Kea passes all conformance tests of the tool schema.

## Phase 3: Review, API checks, Kea Gym and .NET 10 upgrades (6–7 weeks), v0.3

- Semantic diff as an MCP tool, a CLI report and a CI step for pull requests.
- **Review guide:** each agent change comes with a short walkthrough for the human reviewer. The parts appear in the
  order the code runs, the risky parts come first, and the noise is hidden. Each part links to its reason (the task
  or the requirement) and to its evidence (tests, contracts). The risk of a part comes from its effects, its blast
  radius, its test coverage and its public API changes.
- Blast radius before an edit.
- Public API checks with ApiCompat and PublicApiAnalyzers.
- Rules as code: team rules and layer rules become Roslyn analyzers.
- Mutation testing of changed code with Stryker.NET.
- **GitHub integration:** a GitHub Action posts the semantic diff, the blast radius and the public API checks as review
  comments on a pull request. It also writes its findings as SARIF files, so that they show in GitHub code scanning.
  A setup step installs Kea for the Copilot coding agent.
- **Kea Gym:** Kea makes verified .NET tasks from real repositories. It reverts a fix commit that has tests, and the
  fix's tests become the hidden check. Each task is a reproducible environment with an automatic check (compile,
  tests, public API checks), for agent evals and for model training. Only repositories with a permissive license are used.
- **.NET 10 upgrade recipe:** a codemod moves .NET 8 and .NET 9 projects to .NET 10: target frameworks, package
  versions and API changes, verified by the build and the tests. .NET 8 and .NET 9 reached end of support on
  10 November 2026, so many companies upgrade now.
- **Native AOT readiness:** a report of the trim and AOT warnings (`IL2xxx`, `IL3xxx`) and the reflection they come
  from, with a proposed fix for each.

**Done when:**
- On 20 real pull requests, the semantic diff separates moved, renamed and formatted code from logic changes.
- 5 developers review 20 agent pull requests with and without the review guide. With the guide, review time drops
  by at least 30%, and the developers find the same number of planted bugs.
- The mutation report for changed code is ready in less than 5 minutes.
- The GitHub Action posts a review on a real pull request, and its SARIF findings show in code scanning.
- Kea Gym makes 100 verified tasks. Each task fails before its fix and passes after it.
- Kea upgrades 3 public .NET 8 solutions to .NET 10, and their builds and tests stay green.
- The Native AOT report lists every `IL2xxx` and `IL3xxx` warning of a sample app, each with a proposed fix.

## Phase 4: Verifiable C# (4–5 weeks), v0.4

The goal is C# that agents write and a tool can verify. These features bring the main ideas of an AI-first
language to C#, so agents keep all of C#'s training data and ecosystem.

- **Contracts:** `Contract.Requires` and `Contract.Ensures` in plain C#, in a small `Kea.Contracts` package, so the
  compiler checks their types. Kea generates property tests from the contracts, checks them at run time in test
  builds, and reports each violation with a counterexample.
- **Explicit effects:** `[Effects(...)]` attributes with the effects `None`, `Clock`, `Random`, `FileSystem`, `Network`
  and `Database`. An analyzer checks each method body against its declaration. Kea also infers the effects of each
  method and its callees, so an agent can ask, for example, which methods in a change touch the network.
- **Agent-strict profile:** a set of analyzers that allow 1 pattern for each common task, for example
  `TimeProvider` instead of `DateTime.Now`, `await` instead of `.Result`, `is null` instead of `== null`, and log
  message templates instead of interpolated strings. Each rule has a code fix. A profile file turns rules on.
- **Readability gate:** checks agent-written code for cognitive complexity, method length, duplicate code, and names
  that match the team's glossary of domain terms. The agent fixes each finding before a human sees the change.
  Agents often write long, repeated code that humans struggle to maintain.
- The machine-readable errors from phase 2 also carry the contract counterexamples and the effect paths.

**Done when:**
- The property tests from contracts find at least 9 of 10 planted bugs in a set of methods with contracts.
- The inferred effects match hand-checked effects for 100 methods in the benchmark corpus.
- With all agent-strict fixes applied to `clean-architecture`, the build and the tests stay green.
- Agent changes in the eval tasks do not raise the cognitive complexity or the duplication above the repository's
  own average.
- Agents that use contracts and the agent-strict profile solve more `bugfix` eval tasks than agents without them.

## Phase 5: Parallel agents, cloud and governance (6–8 weeks), v1.0

- Many agents on 1 base Roslyn `Solution` snapshot, with early conflict detection.
- Semantic merge on the syntax tree.
- Shared index cache: CI builds the index for each commit, and a new sandbox downloads it.
- Subscriptions to diagnostics, test results and changes from other agents.
- Sandbox for agent commands: Seatbelt (macOS), bubblewrap (Linux), AppContainer and Job Objects (Windows).
- Package checks: existence, age, downloads, vulnerabilities, license.
- Secret masks in all output to agents.
- **Agent run monitor:** Kea sees every tool call, so it warns early when a run goes wrong. For example, the agent
  edits code outside the blast radius, the same build fails again and again, or the agent reads 1 method and then
  changes another. Most agent failures start early and stay hidden until recovery is impossible.
- **AI provenance in the SBOM:** each edit goes through Kea, so Kea records which agent and model wrote each change.
  It adds this record to a CycloneDX SBOM, with a signed in-toto attestation for each change. It also checks
  agent-written code against known open source code for its license origin. This helps with the EU Cyber Resilience
  Act, whose SBOM and vulnerability-handling rules start on 11 December 2027.
- **Approval points:** rules such as "changes to payment code or to public APIs need a human approval". The agent
  stops and asks, with a short summary of the change and its evidence, and continues after the approval.
- **Attention queue:** 1 list of everything that waits for a human across all agents: approvals, failed checks and
  questions, sorted by urgency. It is an API in this phase, and the start page of the app in phase 9.

**Done when:**
- 10 agents work on `dotnet/roslyn` with less than 3 times the memory of 1 agent.
- A new sandbox is warm in less than 10 s.
- On recorded eval runs, the monitor warns before the end of at least half of the failed runs, and it warns in
  fewer than 10% of the passed runs.
- Kea makes a CycloneDX SBOM for a pull request that lists each agent-written change with its agent, its model and
  a signed attestation.
- A rule stops an agent change in a protected area, and the agent continues after a human approves it.
- The attention queue lists every open approval, failed check and question of 10 agents, sorted by urgency.

## Phase 6: System knowledge, security and verified modernization (9–11 weeks), v1.1

- Cross-repo graph: HTTP clients to endpoints, message publishers to handlers, NuGet SDK calls to source or
  decompiled code (ILSpy).
- Contract checks across services: HTTP routes, message contracts, database schemas.
- History for each symbol: commits, pull requests and work items.
- Cached summaries for each project, namespace and type.
- **NuGet vulnerability reachability:** Kea extends the call graph into the NuGet packages and checks whether the
  app can reach each vulnerable method. An unreachable vulnerability gets a lower priority. Socket analyzes .NET only
  at the class level, so function-level reachability is a gap for .NET.
- **Spec traceability:** Kea links the requirements in Spec Kit or Kiro files to symbols, tests and contracts. It
  reports which requirements have no test and which code belongs to no requirement. Regulated industries, such as
  medical software, need this traceability.
- **Knowledge map:** shows which code agents wrote, which person reviewed it, and which areas no person has
  reviewed. It measures the risk that nobody in the team understands a part of the code.
- **Architecture diagrams:** dependency diagrams and the sequence of calls for a request, drawn from the real code
  graph as Mermaid diagrams, so that humans understand a system faster.
- **Behavior diff** (moved from the runtime phase): run the same tests or recorded HTTP requests before and after a change,
  and compare the output values, not only pass or fail.
- **Verified modernization:** migration recipes as codemods, each verified by the build, the tests and the behavior
  diff. The first recipe is .NET Framework to .NET (SDK-style projects and API replacements). Later recipes are WCF
  to CoreWCF or gRPC, and EF6 to EF Core. Microsoft's GitHub Copilot app modernization for .NET is the competitor,
  so Kea must win on proof that the behavior stays the same.

**Done when:**
- Kea finds all consumers of an event across 5 repositories in less than 1 s.
- On a sample app with known vulnerable NuGet packages, Kea marks each vulnerable method as reachable or unreachable,
  and a manual check confirms each result.
- Kea links each requirement of a Spec Kit sample to its code and tests, and lists the requirements without tests.
- For a repository with agent-written code, the knowledge map lists the code that no person has reviewed.
- The sequence diagram for an endpoint of `clean-architecture` matches the real calls, checked by hand.
- Kea migrates a public .NET Framework project to .NET 10, and the behavior diff shows no change in its tests and
  recorded requests.

## Phase 7: Runtime (4–6 weeks), v1.2

- Run programs. Debugger through netcoredbg and DAP, as agent tools.
- Tracepoints that save values and do not stop the program.
- Performance check of changed hot methods against the base.
- Hot reload as an agent tool.
- Profiler: EventPipe traces and ClrMD heap analysis.
- OpenTelemetry: map exceptions and traces, also from production, to code lines.

**Done when:** the agent solves the eval tasks for performance, production errors and weak tests.

## Phase 8: Full-state recording (2–4 months), v2.0

Passenger's 0.5.0 branch records calls, arguments and return values. Kea records more:

- Field writes, allocations and the flow of `async` code across threads.
- Queries on the recording, for example "When did `invoice.Insurer` become null?"
- Recording files that you can save and share.
- Automatic recording of failed tests in CI, attached to the failure.
- Recorder: a native profiler DLL through `ICorProfiler`, in C++, Rust, or C# with Native AOT.

**Done when:** a real ASP.NET Core request is recorded with less than 10 times slowdown, and a "last write" query
answers in less than 1 s.

## Phase 9: Clients (4–8 weeks)

- LSP and DAP servers for any editor: VS Code forks, Zed, Neovim.
- A Kea desktop app with Avalonia, review-first: agent tasks, diffs, test results, recordings. Its start page is the
  attention queue from phase 5, and each change opens with its review guide from phase 3.
- A full code editor comes last, and only if users ask for it.

**Done when:** all agent work is reviewed in the Kea app, and no UI frame takes longer than 16 ms.

## Phase 10: Breadth

- Extension API: each extension runs in its own `AssemblyLoadContext` or process.
- Web languages through existing language servers.
- Database tools, Docker tools and .NET Aspire tools.
- XAML support, Godot and Unity.
