# Kea

Kea is an AI-first, high-performance headless engine for .NET. Coding agents use it through MCP to read, change and
verify C# code. It runs beside any IDE or agent, and many agents can share 1 engine.

> **Status: phase 0.** The engine does not exist yet. This phase builds the measurement tools first: a benchmark
> harness, an eval set and CI. See the [roadmap](docs/roadmap.md).

## Why Kea

- **Speed at scale.** An on-disk index, and many agents on 1 shared Roslyn snapshot instead of 1 IDE for each agent.
- **Verification.** Virtual forks compile and test a change in memory before the engine writes it. Contract checks,
  semantic diff and mutation testing show what a change really does.
- **Code mode.** An agent sends a small C# script that runs on the semantic model. 1 script replaces many tool calls.
- **System knowledge.** A cross-repository graph links HTTP clients to endpoints and message publishers to handlers.
- **Full-state recording.** A recorder saves field writes, allocations and `async` flow, so an agent can ask
  "When did this field become null?"

## Repository layout

| Folder | What it holds |
|---|---|
| `src/` | The engine projects. They are empty in phase 0. `Kea.Cli` is the `kea` command. |
| `bench/` | The benchmark harness and its corpus (`corpus.json`). See [benchmarks](docs/benchmarks.md). |
| `evals/` | The eval harness and its tasks (`tasks/*/task.json`). See [evals](docs/evals.md). |
| `tools/` | Helpers that the benchmark and eval tools share. |
| `tests/` | Unit tests. |

## Build and test

You need the .NET 10 SDK (10.0.103 or later) and Git.

```sh
dotnet build Kea.slnx -c Release
dotnet test --solution Kea.slnx -c Release --no-build
```

## License

[Apache License 2.0](LICENSE). See also [NOTICE](NOTICE).
