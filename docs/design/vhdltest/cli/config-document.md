### ConfigDocument

![Cli Structure](CliView.svg)

#### Purpose

`ConfigDocument` is responsible for reading the YAML configuration file that specifies
the VHDL test suite to run. It exposes the list of VHDL source file paths and test bench
patterns required to execute a test run.

#### Data Model

**Files**: `string[]` — Array of VHDL source file paths to compile, as read from the YAML
`files` key. Defaults to an empty array when the key is absent or explicitly set to null.

**Tests**: `string[]` — Array of VHDL test bench entity names to execute, as read from the YAML
`tests` key. Defaults to an empty array when the key is absent or explicitly set to null.

#### Key Methods

**ReadFile**: Reads the YAML configuration file at the given path.

- *Parameters*: `string filename` — path to the YAML configuration file.
- *Returns*: `ConfigDocument` — a fully populated document instance.
- *Preconditions*: `filename` must be a readable file path containing valid YAML that is a
  configuration document.
- *Postconditions*: Returns a `ConfigDocument` with `Files` and `Tests` populated from the
  YAML content; throws if the file is absent or the content is not a configuration document.

Reads the file content via `File.ReadAllText` and gives the text to the YAML part of the class
(`ConfigDocument.Yaml.cs`), which reads it with SharpYaml as parsing events, builds a small
tree of scalar, sequence, and mapping nodes (an alias stands for the node of its anchor and is
never expanded), and fills a new `ConfigDocument` from the tree. Throws
`InvalidOperationException` if the text holds no document or only a null document. A
`ConfigDocument` that is returned always has non-null arrays: a missing key and an explicit
null (`files: null`) are both empty arrays.

The rules that the YAML part applies, which are the rules that the configuration has always
had:

- The text holds one YAML document. A second document, even an empty one, is refused, and a
  syntax error anywhere in the text is refused. The nesting limit is 64 levels.
- The document is a mapping, without a tag, whose keys are the scalars `files` and `tests`
  only (compared as written, so keys are case sensitive and a merge key `<<` is an unknown
  key). A key that is an alias or a collection is refused. A key written twice keeps its
  last value, even a null.
- Each value is null or a sequence, without a tag, of scalars. A plain scalar that is
  empty, `~`, `null`, `Null`, or `NULL` is null, and a null entry stays null in the array.
  Any other scalar is its text as written, whatever its style, so `123`, `true`, and `'null'`
  stay text.
- An explicit tag on a scalar is accepted for `!!str` (the text), `!!int`, `!!float`, and
  `!!bool` (the value is read and its invariant text is returned, so `!!int 0x10` is `16`
  and `!!bool yes` is `True`), `!!timestamp` (the date as `yyyy-MM-dd` when it has no time of
  day, otherwise the invariant general date and time), and `!!map` on a mapping entry (the
  text `(Collection)`). Any other tag, and a text that does not match its tag, is refused.
  A tag on a key is ignored.
- An anchor must be defined before the alias that names it.

A document that is valid YAML but breaks these rules is refused with an `InvalidDataException`
that names the problem and its one-based line and column.

#### Behavior Notes

SharpYaml follows YAML 1.2 more strictly than the library that it replaced, so a few inputs
that were read before are now refused, and the reason of a syntax error comes from the new
parser (the inner exception only; the error shown to the user is unchanged):

- A control character, or any character outside the YAML character set, is refused.
- The closing bracket of a multi-line flow sequence, and its continuation lines, must be
  indented below the key (`files: [` followed by `]` in column 1 is refused); block lists are
  unaffected.
- A plain scalar in a flow sequence cannot start with `@`, a backtick, `%`, `|`, or `>`; quote
  it. A quoted scalar that continues on a following line must be indented.
- A `%YAML 1.0` directive is refused.

#### Error Handling

`ReadFile` throws `ArgumentNullException` if `filename` is null (via
`ArgumentNullException.ThrowIfNull`). This is a programmer-error guard, not a user-facing
runtime error. `ReadFile` propagates `FileNotFoundException` from `File.ReadAllText` if
the specified file does not exist. It throws `InvalidOperationException` if the
document is null or if any exception is raised while reading the YAML (not only
SharpYaml exceptions — all exceptions from the reader are caught and wrapped, with the
original as the inner exception).
All three exception types propagate through `Options.Parse` to `Program.Run`, which catches
and reports them via `Context.WriteError`.

#### Dependencies

- **SharpYaml** — provides the YAML parser and its parsing events (see *SharpYaml
  Integration Design*).
- **System.IO.File** — reads the raw YAML content from disk.

#### Callers

- **Options** — calls `ConfigDocument.ReadFile(args.ConfigFile)` inside `Options.Parse`.
