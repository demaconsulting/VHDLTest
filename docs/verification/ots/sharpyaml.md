## SharpYaml Verification

### Verification Approach

SharpYaml is verified through the `ConfigDocument` unit tests in
`test/DEMAConsulting.VHDLTest.Tests/Cli/ConfigDocumentTests.cs` and the `Options` integration tests in
`test/DEMAConsulting.VHDLTest.Tests/Cli/OptionsTests.cs`. The `Options.Parse` method under test calls
`ConfigDocument.ReadFile`, which reads the text with the SharpYaml parser directly; passing tests confirm that SharpYaml
correctly presents YAML configuration files to `ConfigDocument`. SharpYaml is exercised through the call chain
`Options.Parse → ConfigDocument.ReadFile → SharpYaml Parser`. No mocking of SharpYaml is performed — the real library is
exercised in all test scenarios. The version is a plain (minimum) version, so an update that changes the behavior fails
these tests, and is then handled by fixing the reader or the tests and reviewing the evidence below.

### Test Environment

Standard .NET test runner environment — no additional setup required. Tests run on
Ubuntu, Windows, and macOS in the CI matrix.

### Acceptance Criteria

All `ConfigDocumentTests` and `OptionsTests` tests pass under `dotnet test` on all supported platforms. A passing test
run constitutes evidence that SharpYaml presented YAML content correctly for all tested input scenarios.

### Test Scenarios

- **Valid configuration file is parsed successfully**: `Options_Parse_ValidConfigFile_ParsesSuccessfully` and
  `ConfigDocument_ReadFile_ValidFile_ReadsSuccessfully` verify that a well-formed YAML configuration file is read into
  a `ConfigDocument` with all expected fields populated (requirement `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Configuration read with the verbose flag**: `Options_Parse_WithVerboseFlag_ParsesSuccessfully` verifies that the two
  files of a configuration read through SharpYaml are present in the `Options` record when the verbose flag is given
  (requirement `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Configuration read with a custom test**: `Options_Parse_WithCustomTest_ParsesSuccessfully` verifies that the two
  tests of a configuration read through SharpYaml are present in the `Options` record when a test is named on the
  command line (requirement `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Every YAML style is read**: `ConfigDocument_ReadFile_YamlStyles_AreRead` reads the same configuration written as
  block and flow collections, quoted keys, an explicit document, Windows line endings, and explicit keys, confirming
  that SharpYaml presents each style correctly (requirement `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Anchors and aliases are resolved**: `ConfigDocument_ReadFile_AnchorsAndAliases_AreResolved` reuses a list and a
  scalar through aliases, confirming that SharpYaml reports aliases and anchors (requirement
  `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Scalars keep the written text**: `ConfigDocument_ReadFile_ScalarValues_KeepWrittenText` reads numbers, booleans, a
  date, block scalars, and quoted null spellings as the text that was written (requirement
  `VHDLTest-OTS-SharpYaml-ParseYaml`).
- **Malformed YAML is reported**: `ConfigDocument_ReadFile_MalformedContent_ThrowsInvalidOperationException` and
  `ConfigDocument_ReadFile_SyntaxError_ReportsFileAndKeepsParserException` verify that a syntax error is surfaced as an
  `InvalidOperationException` that keeps the SharpYaml exception, with its position, as the inner exception
  (requirement `VHDLTest-OTS-SharpYaml-SourcePositions`).
- **Refused documents carry a position**: `ConfigDocument_ReadFile_InvalidContent_IsRefusedWithReasonAndPosition`
  verifies the one-based line and column, built from the start `Mark` of the node, that the reasons of unknown keys,
  aliases, second documents, wrong shapes, and tags carry (requirement `VHDLTest-OTS-SharpYaml-SourcePositions`).
- **Nesting beyond the limit is refused**: `ConfigDocument_ReadFile_NestingBeyondLimit_IsRefusedWithoutOverflow` reads
  flow sequences nested 64, 65, 5000, and 200000 levels deep and sees an ordinary exception, not the end of the
  process; `ConfigDocument_ReadFile_DeepUnknownKey_ReportsNestingLimit` verifies the limit for a mapping that is nested
  70 levels deep (requirement `VHDLTest-OTS-SharpYaml-Limits`).
- **Aliases are not expanded**: `ConfigDocument_ReadFile_AliasBomb_IsRefusedWithoutExpansion` reads ten levels of lists
  that hold ten aliases each and is refused at once (requirement `VHDLTest-OTS-SharpYaml-Limits`).
- **Characters outside the YAML character set are refused**: `ConfigDocument_ReadFile_ControlCharacter_Throws` verifies
  that a control character in a scalar is a SharpYaml exception (requirement `VHDLTest-OTS-SharpYaml-Limits`).
