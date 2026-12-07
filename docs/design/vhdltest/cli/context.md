### Context

![Cli Structure](CliView.svg)

#### Purpose

`Context` is responsible for parsing the raw command-line argument array, exposing typed
properties for each recognized flag and path, providing I/O output methods that write to both
the console and an optional log file, and accumulating an error count that determines the
process exit code.

#### Data Model

**_log**: `StreamWriter?` — Private backing field holding the optional log-file writer opened
when `--log` is specified. Set to `null` after the writer is closed by `Dispose()`.

**Version**: `bool` — True when `--version` or `-v` was passed on the command line.

**Help**: `bool` — True when `--help`, `-h`, or `-?` was passed on the command line.

**Silent**: `bool` — True when `--silent` was passed. Suppresses all console output.

**Verbose**: `bool` — True when `--verbose` was passed. Enables verbose output via
`WriteVerboseLine`.

**ExitZero**: `bool` — True when `--exit-0` or `-0` was passed. Instructs the caller to
suppress non-zero exit codes on test failures.

**Validate**: `bool` — True when `--validate` was passed. Instructs the caller to perform
self-validation.

**Depth**: `int` — Heading depth for validation reports. Defaults to `1`. Set via `--depth`.

**ConfigFile**: `string?` — Path to the YAML configuration file, set via `-c` or `--config`.
Null if not specified.

**ResultsFile**: `string?` — Path to the results output file, set via `-r`, `--result`, or
`--results`. Null if not specified.

**Simulator**: `string?` — Name of the simulator to use, set via `-s` or `--simulator`.
Null if not specified.

**CustomTests**: `IReadOnlyList<string>?` — Optional list of specific test names to run,
collected from positional arguments or after `--`. Null if no tests were specified.

**Errors**: `int` — Running count of errors reported via `WriteError`. Incremented each time
`WriteError` is called.

**ExitCode**: `int` — Computed property: returns `1` if `Errors > 0`, otherwise `0`.

#### Key Methods

**Create**: Parses raw command-line arguments and returns an initialized Context instance.

- *Parameters*: `string[] args` — the process argument array.
- *Returns*: `Context` — a fully initialized context; caller is responsible for disposal.
- *Preconditions*: `args` must not be null.
- *Postconditions*: All recognized flags are parsed into the corresponding properties; any
  unrecognized flags or missing argument values throw `InvalidOperationException`.

Iterates through `args` using an enumerator and switches on each token to set boolean flags or
read the following token as a value argument. The following tokens are accepted:

| Property set | Accepted tokens | Notes |
| ----------------- | ------------------------------------------- | ------------------------------------------ |
| `Version` | `-v`, `--version` | Sets `Version = true` |
| `Help` | `-h`, `-?`, `--help` | Sets `Help = true` |
| `Silent` | `--silent` | Sets `Silent = true` |
| `Verbose` | `--verbose` | Sets `Verbose = true` |
| `ExitZero` | `-0`, `--exit-0` | Sets `ExitZero = true` |
| `Validate` | `--validate` | Sets `Validate = true` |
| `Depth` | `--depth <n>` | Integer ≥ 1; throws on invalid value |
| `_log` | `-l`, `--log <file>` | Creates the missing folder and opens a `StreamWriter` for the log file |
| `ConfigFile` | `-c`, `--config <file>` | Sets `ConfigFile` to the next token |
| `ResultsFile` | `-r`, `--result`, `--results <file>` | Sets `ResultsFile` to the next token |
| `Simulator` | `-s`, `--simulator <name>` | Sets `Simulator` to the next token |
| `CustomTests` | `--` followed by remaining args | Collects all remaining tokens |
| `CustomTests` | Any positional arg not starting with `-` | Appended to the custom tests list |

Unrecognized tokens starting with `-` throw `InvalidOperationException`.

**Note on value-argument token consumption**: `GetArgument()` advances the enumerator to the next
token and returns it. When the arguments are exhausted, or when the next token is one of the
tool's own option names (the `KnownOptions` set, for example `--log --silent`), it throws
`InvalidOperationException` with the option's missing-value message, so no file named after an
option is ever created. Other tokens that start with `-` but are not option names (for example
`--simulator -custom`) are accepted as values.

**Log file**: `OpenLogFile()` calls `PathHelpers.CreateParentDirectory` to create the missing folder
of the log file and then opens the `StreamWriter`. A file-system error or malformed path
(`PathHelpers.IsFileWriteError`) is wrapped in an `InvalidOperationException` with the message
`Failed to open log file '<path>': <reason>`.

#### Error Handling

`Create` throws `ArgumentNullException` if `args` is null (via `ArgumentNullException.ThrowIfNull`).
It throws `InvalidOperationException` for unrecognized option flags (tokens beginning with `-`)
or when a value argument is required but the argument array is exhausted or the next token is an
option name. A log file that cannot be opened also throws `InvalidOperationException`. An invalid value for
`--depth` (non-integer or less than 1) also throws `InvalidOperationException`. All exceptions
from `Create` propagate to `Program.Main`, which catches and reports them.

`WriteError` never throws — a null `message` is silently accepted. The error count accumulated
in `Errors` is used by `Program.Main` to set `Environment.ExitCode` via `Context.ExitCode`.

#### Dependencies

- **System.IO** — `StreamWriter` for optional log-file output.
- **PathHelpers** — creates the folder of the log file and classifies file write failures.
- **System.Console** — console output and foreground color control.

#### Callers

- **Program** — calls `Context.Create(args)` in `Main` and consumes all Context properties and
  I/O methods in `Run`.
- **Simulators** — each of the six concrete production simulators (`GhdlSimulator`,
  `ModelSimSimulator`, `QuestaSimSimulator`, `VivadoSimulator`, `ActiveHdlSimulator`, and
  `NvcSimulator`) calls `context.WriteVerboseLine` during `Compile`/`Test` to report the
  simulator path, library/output directory, and generated script file when `--verbose` is set.
  The seventh concrete simulator, `MockSimulator`, is a test double that also calls
  `context.WriteVerboseLine`, but only to report the start of the compile/test operation — it
  does not report simulator path, library/output directory, or script details.
- **Run** — `RunProcessor` calls `context.WriteVerboseLine` to report the working directory and
  launched command line before executing an external process.
- **Results** — `TestResult` calls `context.Write`/`context.WriteLine` to report a single test
  outcome; `TestResults` calls `context.Write`/`context.WriteLine` to report build progress and
  the overall passed/failed summary; `RunResults` calls `context.Write`/`context.WriteLine` to
  echo classified output lines in their severity color.
- **SelfTest** — `Validation` calls `Context.Create(args)` in `RunVhdlTest(string[] args)` to
  construct a fresh, independent `Context` for each in-process self-validation invocation, and
  calls `context.WriteLine`/`WriteError` on the caller-supplied outer `Context` to report the
  system-information table, per-check pass/fail lines, and the total/passed/failed summary.
