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

The rules that the YAML part applies are those of strict YAML 1.2 with the Core schema; no input
is relaxed or pre-processed:

- The text holds one YAML document. A second document, even an empty one, is refused, and a
  syntax error anywhere in the text is refused. The nesting limit is 64 levels.
- The document is a mapping whose keys are the scalars `files` and `tests`
  only (compared as written, so keys are case sensitive and a merge key `<<` is an unknown
  key, never expanded). A key that is an alias or a collection is refused. A key written twice
  is refused as `Duplicate key`, at the second occurrence.
- Each value is null or a sequence of scalars. A plain scalar with no tag that is
  empty, `~`, `null`, `Null`, or `NULL` is null, and a null entry stays null in the array.
  Any other scalar is its text as written, whatever its style, so `123`, `true`, `yes`, and
  `'null'` stay text.
- A tag is checked on every node, key or value. Only the Core schema tags (`!!null`, `!!bool`, `!!int`, `!!float`,
  `!!str`, `!!seq`, `!!map`) are allowed; any other tag is refused with `Encountered an unresolved tag`, so
  `!!timestamp`, `!!binary`, and a local tag such as `!custom` are refused. A Core tag that does not match its
  node is refused with `The tag ... does not match the value`: `!!int`, `!!float`, `!!bool`, and `!!null` fit
  only text that the Core schema reads as that type (`!!bool yes`, `!!int 1_000`, `!!int 0b11`, and
  `!!int 12:30` are refused), `!!seq` fits only a sequence, `!!map` only a mapping, and `!!str` any scalar. A tag never
  converts a value: `!!int 10` is the text `10`, and `!!str null` is the text `null`, while `!!null` gives null.
  A scalar in a list is never a collection, so `!!map` on an entry is refused as an entry that is not a scalar.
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
