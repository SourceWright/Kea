# Roadmap

The times assume 1 full-time developer who runs several coding agents in parallel. For a side project, multiply
them by 2 to 3. Measure the real pace in phases 0 and 1, then plan again.

## Position

| | Passenger | Kea |
|---|---|---|
| Main user | A human in a desktop IDE, with agents as guests | Agents first, humans as reviewers |
| Shape | A full IDE. Agents get the same IDE without a window. | A light headless engine beside any IDE or agent |
| Scale | 1 IDE for each agent | Many agents on 1 shared engine and snapshot |
| Main values | Debugger, profiler, Hot Reload, XAML, Godot | Speed at scale, verification, code mode, cross-repo knowledge, full-state recording |

Compare each Kea release with Passenger's latest release. If Passenger adds a Kea feature, move the effort to the
next difference.

## Rules for every phase

- A release must not be slower than the previous release.
- A new feature must improve the eval results or a benchmark. If it does not, it does not ship.

## Phase 0: Foundations (1 week)

- [ ] Check the Kea name: domain, GitHub organization, EUIPO and USPTO trademarks.
- [x] Repository, MIT license, CI, contribution guide.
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

**Done when:** `dotnet/roslyn` opens warm in less than 3 s, find usages takes less than 100 ms, and query tasks use at
least 50% fewer tokens than the baseline.

## Phase 2: Safe changes (3–4 weeks), v0.2

- Structural edits by symbol, plus the Roslyn and Roslynator refactorings and the formatter.
- Virtual forks: compile and test a change in memory.
- An incremental compile after each edit. The agent gets only the new diagnostics.
- Build, test run and test impact analysis from Coverlet data.
- Codemods through code mode: a change set goes through a virtual fork and verification before Kea writes it.
- A checkpoint for each agent task, and undo of the full task.

**Done when:** a typical edit is verified in less than 10 s in a solution with 50 projects, 5 virtual forks use less
than 2 times the memory of 1 fork, and a codemod changes 1,000 files with the build and tests green.

## Phase 3: Review and contracts (2–3 weeks), v0.3

- Semantic diff as an MCP tool, a CLI report and a CI step for pull requests.
- Blast radius before an edit.
- Public API checks with ApiCompat and PublicApiAnalyzers.
- Rules as code: team rules and layer rules become Roslyn analyzers.
- Mutation testing of changed code with Stryker.NET.

**Done when:** on 20 real pull requests, the semantic diff separates moved, renamed and formatted code from logic
changes, and the mutation report for changed code is ready in less than 5 minutes.

## Phase 4: Parallel and cloud agents (4–6 weeks), v1.0

- Many agents on 1 base Roslyn `Solution` snapshot, with early conflict detection.
- Semantic merge on the syntax tree.
- Shared index cache: CI builds the index for each commit, and a new sandbox downloads it.
- Subscriptions to diagnostics, test results and changes from other agents.
- Sandbox for agent commands: Seatbelt (macOS), bubblewrap (Linux), AppContainer and Job Objects (Windows).
- Package checks: existence, age, downloads, vulnerabilities, license.
- Secret masks in all output to agents.

**Done when:** 10 agents work on `dotnet/roslyn` with less than 3 times the memory of 1 agent, and a new sandbox is
warm in less than 10 s.

## Phase 5: System knowledge (4–6 weeks), v1.1

- Cross-repo graph: HTTP clients to endpoints, message publishers to handlers, NuGet SDK calls to source or
  decompiled code (ILSpy).
- Contract checks across services: HTTP routes, message contracts, database schemas.
- History for each symbol: commits, pull requests and work items.
- Cached summaries for each project, namespace and type.

**Done when:** Kea finds all consumers of an event across 5 repositories in less than 1 s.

## Phase 6: Runtime (4–6 weeks), v1.2

- Run programs. Debugger through netcoredbg and DAP, as agent tools.
- Tracepoints that save values and do not stop the program.
- Behavior diff of output values before and after a change.
- Performance check of changed hot methods against the base.
- Hot reload as an agent tool.
- Profiler: EventPipe traces and ClrMD heap analysis.
- OpenTelemetry: map exceptions and traces, also from production, to code lines.

**Done when:** the agent solves the eval tasks for performance, production errors and weak tests.

## Phase 7: Full-state recording (2–4 months), v2.0

Passenger's 0.5.0 branch records calls, arguments and return values. Kea records more:

- Field writes, allocations and the flow of `async` code across threads.
- Queries on the recording, for example "When did `invoice.Insurer` become null?"
- Recording files that you can save and share.
- Automatic recording of failed tests in CI, attached to the failure.
- Recorder: a native profiler DLL through `ICorProfiler`, in C++, Rust, or C# with Native AOT.

**Done when:** a real ASP.NET Core request is recorded with less than 10 times slowdown, and a "last write" query
answers in less than 1 s.

## Phase 8: Clients (4–8 weeks)

- LSP and DAP servers for any editor: VS Code forks, Zed, Neovim.
- A Kea desktop app with Avalonia, review-first: agent tasks, diffs, test results, recordings.
- A full code editor comes last, and only if users ask for it.

**Done when:** all agent work is reviewed in the Kea app, and no UI frame takes longer than 16 ms.

## Phase 9: Breadth

- Extension API: each extension runs in its own `AssemblyLoadContext` or process.
- Web languages through existing language servers.
- Database tools, Docker tools and .NET Aspire tools.
- XAML support, Godot and Unity.
