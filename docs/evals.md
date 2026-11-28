# Evals

The eval harness (`evals/Kea.Evals`) gives a coding agent real tasks on public .NET repositories and checks the
result. It measures 3 things for each tool set: the success rate, the tokens and the time.

Kea must beat 2 baselines on the same tasks:

| Tool set | What the agent gets |
|---|---|
| `files` | Only the built-in file tools: read, search, edit, and `dotnet` and `git` commands. |
| `passenger` | The file tools and Passenger's MCP server (`--mcp FOLDER`). |
| `kea` | The file tools and Kea's MCP server. From phase 1. |

## Status

3 tasks exist, all of category `query`. The phase 0 target is 20 to 50 tasks over all categories. No baseline run
has been made yet.

## Task format

Each task is a folder `evals/tasks/{id}/` with a `task.json`:

```json
{
  "id": "ca-done-writers",
  "title": "Find the files that write TodoItem.Done",
  "category": "query",
  "repository": "https://github.com/jasontaylordev/CleanArchitecture",
  "commit": "f7f977156ccfbea21f5789863acb74bb79c01273",
  "solution": "CleanArchitecture.slnx",
  "prompt": "Which files under src/ assign a value to ...",
  "check": { "kind": "answer", "expected": [ "src/Application/..." ] },
  "timeoutMinutes": 15,
  "tags": [ "find-usages" ]
}
```

- **Categories:** `query`, `bugfix`, `feature`, `refactor`, `performance`, `production-error`, `weak-tests`.
- **`answer` check:** the runner adds an answer format to the prompt. The reply must end with a JSON array of strings.
  The task passes when the array has exactly the expected items, in any order. The result also records precision and
  recall.
- **`command` check:** after the agent stops, the runner copies `check.files` from the task folder into the
  repository (for example hidden tests), then runs `check.command` there. Exit code 0 is a pass.

## Add a task

1. Pin the repository to a full commit SHA.
2. Write a prompt with 1 clear answer. Say what to count and what not to count.
3. Check the expected answer against the source at that commit. Never guess it.
4. For a `command` check, confirm that the check fails on the pinned commit and passes with a correct fix.
5. Run `validate`.

## Commands

```sh
cd evals/Kea.Evals
dotnet run -c Release -- validate
dotnet run -c Release -- run --tools files --dry-run      # check out the repositories and print the agent command
dotnet run -c Release -- run --tools files --out files.evals.json
dotnet run -c Release -- run --tools passenger --only ca-done-writers
```

The `claude-code` agent runs `claude -p` with `--output-format json`, `--permission-mode acceptEdits` and a strict MCP
configuration. Set these variables when necessary:

- `KEA_CLAUDE_PATH`: the `claude` executable, when it is not on the PATH.
- `KEA_PASSENGER_PATH`: Passenger's executable, for the `passenger` tool set.

**Each run costs API tokens.** In CI, the evals run only when the repository variable `KEA_EVALS_ENABLED` is `true`
and the secret `ANTHROPIC_API_KEY` exists.
