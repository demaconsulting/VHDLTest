# Configuration

VHDLTest uses YAML configuration files to specify VHDL source files and test benches.

## Configuration File Format

A basic configuration file (`test_suite.yaml`) contains:

```yaml
# List of VHDL source files
files:
  - full_adder.vhd
  - full_adder_pass_tb.vhd
  - full_adder_fail_tb.vhd
  - half_adder.vhd
  - half_adder_pass_tb.vhd
  - half_adder_fail_tb.vhd

# List of test benches to execute
tests:
  - full_adder_pass_tb
  - full_adder_fail_tb
  - half_adder_pass_tb
  - half_adder_fail_tb
```

## Files Section

The `files` section lists all VHDL source files in dependency order:

- List dependencies before files that use them
- Include both design files and test bench files
- Use relative paths from the configuration file location

## Tests Section

The `tests` section specifies which test benches to execute:

- List the entity name of each test bench
- Tests are executed in the order listed
- Test bench entities must be defined in the files section

## YAML Rules

The configuration file is read as YAML 1.2 with these rules:

- The file holds one YAML document: a mapping with the keys `files` and `tests`, both optional. A missing key,
  `files:` with no value, and `files: null` are all an empty list. Any other key (keys are case sensitive), a second
  document, or text that is not valid YAML is the error `Configuration document FILE is invalid`, and a file with no
  content is the error `Configuration document FILE is null`.
- Each key holds a list of scalars. Write them as a block list (`- name`) or as a flow list (`[a, b]`). A value is
  read as the text that is written, so `123`, `true`, `yes`, and `2001-12-14` are text.
- A key that is written twice is an error, reported at its second occurrence. An anchor (`&name`) can be reused with
  an alias (`*name`) after it; a merge key (`<<`) is not supported and is refused as an unknown key.
- A tag never converts a value. `!!str` is accepted on any scalar, `!!int`, `!!float`, `!!bool`, and `!!null` only on
  text of that type as YAML 1.2 writes it (the text is still kept as written), `!!seq` only on a list, and `!!map` only
  on the mapping of the file. Any other tag (`!!timestamp`, `!!binary`, `!custom`) is the error
  `Encountered an unresolved tag`, and a tag on a value that does not fit it (`!!int abc`, `!!bool yes`,
  `!!int 1_000`) is the error `The tag ... does not match the value`.
- The nesting of the file is limited to 64 levels.

A file that was valid before and that this version refuses must be changed in one of these ways:

- A key that is written twice must be written once.
- A `!!timestamp`, `!!int`, `!!float`, `!!bool`, or `!!map` tag must be removed (an unquoted value is still text), or
  the value must be changed to text that fits the tag; quoting a value does not make its tag valid. A `!!map` entry
  in a list must be removed.
- A multi-line flow list must be indented below its key, including the closing bracket; a block list needs no
  change.
- A flow-list entry that starts with `@`, `` ` ``, `%`, `|`, or `>` must be quoted.
- A control character must be removed from the file, or written as an escape in a quoted entry.

## Environment Variables

Configure simulator paths using environment variables:

- `VHDLTEST_ACTIVEHDL_PATH` - Path to Active-HDL installation
- `VHDLTEST_GHDL_PATH` - Path to GHDL installation
- `VHDLTEST_MODELSIM_PATH` - Path to ModelSim installation
- `VHDLTEST_NVC_PATH` - Path to NVC installation
- `VHDLTEST_QUESTASIM_PATH` - Path to QuestaSim installation
- `VHDLTEST_VIVADO_PATH` - Path to Vivado installation

These are only required if simulators are not in the system PATH.
