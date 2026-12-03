## Program

![VHDLTest System Structure](VHDLTestView.svg)

### Purpose

`Program.cs` is the application entry point for VHDLTest. It hands the `help` command to
`HelpCommand`, otherwise creates a `Context` from the raw command-line argument array, dispatches to
the appropriate handler based on the parsed flags, and sets the process exit code on return.

### Data Model

**Version**: `string` — The assembly informational version string, read once at startup from
`AssemblyInformationalVersionAttribute` and cached as a static property.

### Key Methods

**Main**: Application entry point invoked by the .NET runtime.

- *Parameters*: `string[] args` — raw command-line argument array from the host environment.
- *Returns*: void; sets `Environment.ExitCode` on normal exit.
- *Preconditions*: none.
- *Postconditions*: `Environment.ExitCode` is 0 on success or non-zero on failure.

First calls `HelpCommand.Default.TryRun(args, out exitCode)`. The `help` command is not an option,
so `Context.Create` would treat it as a test-bench name; when the help command answers, `Main` sets
`Environment.ExitCode` to its exit code and returns without creating a `Context` (see *Help
Command* in the system design). Otherwise `Main` creates a `Context` from `args`, delegates to
`Run`, then assigns `context.ExitCode` to `Environment.ExitCode`. Catches expected failures
(`IsExpectedError`) to print a red `Error: {message}` line and set exit code 1. Catches all other
exceptions to print the full exception text in red and re-throw so the runtime records the
unhandled exception.

**Run**: Executes the dispatched operation for a given context.

- *Parameters*: `Context context` — parsed command-line context.
- *Returns*: void; result is communicated through `context.ExitCode` and `context.Errors`.
- *Preconditions*: `context` is not null.
- *Postconditions*: appropriate output has been written to the context; `context.ExitCode` reflects
  success or failure.

Dispatches in this order:

1. If `context.Version` — writes the version string and returns.
2. Writes the version banner.
3. If `context.Help` — calls `PrintUsage` and returns.
4. If `context.Validate` — calls `Validation.Run` and returns.
5. If `context.ConfigFile` is null — writes an error, calls `PrintUsage`, and returns.
6. Otherwise — calls `SimulatorFactory.Get`, `Options.Parse`, `TestResults.Execute`,
   `results.PrintSummary`, and optionally `results.SaveResults`. If `context.ExitZero` is
   false and `results.Fails` is non-empty, `context.WriteError(null)` is called to record a
   failure and cause `context.ExitCode` to return non-zero. Catches expected failures
   (`IsExpectedError`) as `Error: {message}` and other exceptions as their full text.

**IsExpectedError**: Classifies an exception as an expected failure.

- *Returns*: `true` for `ArgumentException`, `InvalidOperationException`, `FormatException`,
  `InvalidDataException`, and the file write failures of `PathHelpers.IsFileWriteError`
  (`IOException` and its subclasses, `UnauthorizedAccessException`, `NotSupportedException`).
  Malformed configuration YAML already arrives as `InvalidOperationException` from `ConfigDocument`.

The `[tests]` positional argument — any bare command-line tokens not preceded by a flag, or
any tokens after `--` — is accumulated by `Context.Create` into `Context.CustomTests`. When
`CustomTests` is non-null, `TestResults.Execute` uses it to filter the test benches that are
executed to only those whose names appear in the list; tests present in the configuration file
but absent from `CustomTests` are skipped. When `CustomTests` is null all configured test
benches are executed.

**PrintUsage** (private): Writes the usage/help text to the context output channel.

- *Parameters*: `Context context` — output target.
- *Returns*: void.
- *Preconditions*: `context` is not null.
- *Postconditions*: usage text has been written to the context.

The usage lines are built from `HelpCommand.ToolName` (`Usage: vhdltest [options] [tests]` and
`vhdltest help [topic]`), and the text ends with a blank line and `HelpCommand.Default.Footer`,
the pointer to the help command.

### Error Handling

`Main` catches expected failures (`IsExpectedError`: argument, operation, file-system,
malformed-path, and bad-data errors, such as a missing simulator or a log file that cannot be opened)
and writes a red `Error: {message}` line, setting exit code 1 without a stack trace. It catches all
other exceptions, writes the full exception text in red, and re-throws so the .NET runtime records the
unhandled exception.

`Run` catches expected failures from the test execution path (for example a missing configuration file) and reports
`Error: {message}` via `context.WriteError`. It also catches any other `Exception` and writes the full exception text as
an error. Within the test execution path, `results.SaveResults(context.ResultsFile)` is wrapped in its own inner
`try/catch`: if saving results throws an `Exception`, the error message is written to the context via
`context.WriteError` and execution continues — the results-save failure does not propagate to the outer exception
handlers.

### Dependencies

- **Context** — provides parsed command-line flags and I/O channels.
- **HelpCommand** — answers the `help` command before the options are parsed, and supplies the
  tool name and the footer of the usage text.
- **Options** — holds the parsed test configuration loaded from the YAML file.
- **SimulatorFactory** — resolves the named simulator instance.
- **TestResults** — executes the VHDL tests and serializes results.
- **Validation** — runs the self-validation tests when `--validate` is specified.
- **PathHelpers** — classifies file write failures for `IsExpectedError`.

### Callers

N/A - entry point, called by the host environment.
