# Contributing to Kea

## License of contributions

Kea uses the [Apache License 2.0](LICENSE). Under section 5 of that license, each contribution that you submit is
under the same license. Before Kea accepts its first outside pull request, it will also ask contributors to sign a
contributor license agreement (CLA).

## Requirements

- The .NET 10 SDK, 10.0.103 or later.
- Git.
- For the nightly benchmark tier: the .NET 11 SDK too. See [benchmarks](docs/benchmarks.md).

## Build, test and check

```sh
dotnet build Kea.slnx -c Release
dotnet test --solution Kea.slnx -c Release --no-build
dotnet run --project evals/Kea.Evals -c Release --no-build -- validate
```

The build treats warnings as errors.

## Rules for a pull request

1. Each change comes with its tests.
2. A change must not make a benchmark slower. The Benchmarks workflow compares the base and the head of each pull
   request. See [benchmarks](docs/benchmarks.md).
3. A new feature must improve an eval result or a benchmark. If it improves neither, explain why it is necessary.
4. Pin each corpus entry and each eval task to a full 40-character commit SHA, never to a branch.
5. Before you add an eval task, check its expected answer against the source at the pinned commit.
6. Do not copy code from proprietary products, for example Rider or ReSharper. Code from an MIT or Apache 2.0
   project needs its license notice in `THIRD_PARTY_NOTICES.md`.
7. Never commit secrets, API keys or results that contain machine names.

## Documentation style

Write plain English: short sentences, 1 idea for each sentence, the active voice, and digits for numbers.
