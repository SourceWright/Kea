# Benchmarks

The benchmark harness (`bench/Kea.Benchmarks`) measures how fast an engine opens, compiles and queries real
solutions, and how much memory it uses. In phase 0, the subject is plain Roslyn `MSBuildWorkspace`. That is the
baseline that Kea's engine must beat from phase 1.

## Metrics

Each sample runs in its own process, so each sample starts cold. Lower is better for each metric.

| Metric | What it measures |
|---|---|
| `open_ms` | `MSBuildWorkspace.OpenSolutionAsync`, including the design-time build. |
| `compile_ms` | `GetCompilationAsync` for every project, one after the other. |
| `find_usages_cold_ms` | The first `SymbolFinder.FindReferencesAsync` for each corpus symbol, summed. |
| `find_usages_warm_ms` | The median of the next runs (`--warm-runs`) for each symbol, summed. |
| `managed_mb` | The managed heap after a full GC, with the solution and the compilations still loaded. |
| `peak_working_set_mb` | The peak working set of the measure process. The BuildHost process is not included. |

The result also records counts that are not compared: projects, documents, references found and workspace failures.

## Corpus

`bench/corpus.json` lists the solutions. Each entry is pinned to a full commit SHA.

| Tier | Entries | When it runs |
|---|---|---|
| `pr` | `kea` (this repository), `clean-architecture` (13 projects) | Each pull request |
| `nightly` | `eshop`, `nopcommerce`, `orchardcore`, `roslyn` | By hand while the repository is private, then each night |

The nightly entries need newer SDKs (10.0.401 or the .NET 11 SDK). They are not verified yet.

## Commands

```sh
cd bench/Kea.Benchmarks
dotnet run -c Release -- prepare --tier pr                 # check out and restore the corpus
dotnet run -c Release -- run --tier pr --iterations 5 --out head.bench.json
dotnet run -c Release -- compare --base base.bench.json --head head.bench.json --threshold 0.10
dotnet run -c Release -- list --tier nightly               # entry names, 1 for each line
```

`compare` marks a metric as worse when the head median is more than the threshold (default 10%) above the base
median, and the difference is also more than the noise floor: 5 ms for time, 2 MB for memory. Exit code 1 means a
regression.

## CI

- **Benchmarks** (`.github/workflows/benchmarks.yml`): on each pull request, it builds the base harness and the head
  harness, measures the `pr` tier with each on the same runner, and compares them. In phase 0 both sides measure plain
  Roslyn, so each difference is noise, and the compare step only reports. From phase 1 it blocks the pull request.
- **Nightly** (`.github/workflows/nightly.yml`): measures each `nightly` entry with 3 iterations.

## Noise

On the first local run, `open_ms` for `clean-architecture` was from 5,470 to 7,775 ms over 5 samples. The median
hides most of this spread, but shared CI runners are noisier than a local machine. Measure the noise on CI before the
gate blocks pull requests in phase 1, and raise the threshold or the iterations if necessary.

## First baseline

Plain Roslyn 5.12.0 `MSBuildWorkspace`, .NET 10.0.3, Windows 11, Intel Core i7-9750H, 32 GB RAM.
5 samples, median (lowest to highest).

| Metric | `kea` (10 projects) | `clean-architecture` (13 projects) |
|---|---:|---:|
| `open_ms` | 3,487 (3,447–4,206) | 5,825 (5,470–7,775) |
| `compile_ms` | 2,045 (2,031–2,180) | 3,586 (3,519–3,711) |
| `find_usages_cold_ms` | 727 (709–730) | 540 (518–659) |
| `find_usages_warm_ms` | 1.9 | 3.3 |
| `managed_mb` | 25.8 | 48.9 |
| `peak_working_set_mb` | 186 | 287 |

Kea's phase 1 targets are a warm open of `dotnet/roslyn` in less than 3 s and find usages in less than 100 ms.
