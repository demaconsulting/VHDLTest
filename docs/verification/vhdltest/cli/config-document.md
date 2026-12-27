### ConfigDocument

#### Verification Approach

`ConfigDocument` is verified through unit tests in
`test/DEMAConsulting.VHDLTest.Tests/Cli/ConfigDocumentTests.cs`. Each test writes a
temporary YAML configuration file to disk, calls `ConfigDocument.ReadFile`, and verifies
the returned document's properties. Cleanup is performed in a `finally` block. The missing
file path is tested without creating any file.

#### Test Environment

N/A - standard test environment.

#### Acceptance Criteria

- All unit tests in `ConfigDocumentTests.cs` pass with zero failures.
- `ConfigDocument.ReadFile` reads `files` and `tests` arrays correctly.
- `FileNotFoundException` is thrown when the specified file does not exist.

#### Test Scenarios

**ReadFile_MissingFile_ThrowsFileNotFoundException**: Verifies that calling
`ConfigDocument.ReadFile` with a path that does not exist on disk throws
`FileNotFoundException`, ensuring missing configuration is surfaced as a typed error.
This scenario is tested by `ConfigDocument_ReadFile_MissingFile_ThrowsFileNotFoundException`.

**ReadFile_ValidFile_ReadsSuccessfully**: Verifies that a well-formed YAML configuration
file with two files and two tests is deserialized correctly into a `ConfigDocument` with
`Files` and `Tests` arrays of length 2 containing the expected values.
This scenario is tested by `ConfigDocument_ReadFile_ValidFile_ReadsSuccessfully`.

**ReadFile_InvalidContent_ThrowsInvalidOperationException**: Verifies that a YAML file
whose content deserializes to `null` (e.g., a file containing only `null`) throws
`InvalidOperationException`, ensuring a clear error rather than a null reference downstream.
This scenario is tested by `ConfigDocument_ReadFile_InvalidContent_ThrowsInvalidOperationException`.

**ReadFile_MalformedContent_ThrowsInvalidOperationException**: Verifies that a file with
syntactically invalid YAML throws `InvalidOperationException` (not a raw SharpYaml exception),
confirming that the YAML library exception type is wrapped and does not leak to callers.
This scenario is tested by `ConfigDocument_ReadFile_MalformedContent_ThrowsInvalidOperationException`.

**ReadFile_MissingKeys_ReturnsEmptyArrays**: Verifies that a valid YAML document with no
`files` or `tests` keys returns a `ConfigDocument` with empty (non-null) `Files` and
`Tests` arrays, confirming that absent optional keys default to empty collections.
This scenario is tested by `ConfigDocument_ReadFile_MissingKeys_ReturnsEmptyArrays`.

**ReadFile_YamlStyles_AreRead**: Verifies that the same configuration written as block and
flow collections, with quoted keys and entries, as an explicit document, with Windows line
endings, and with explicit keys is read into the same `Files` and `Tests`.
This scenario is tested by `ConfigDocument_ReadFile_YamlStyles_AreRead`.

**ReadFile_ScalarValues_KeepWrittenText**: Verifies that numbers, booleans, a date, block
scalars, and quoted null spellings are read as the text that was written.
This scenario is tested by `ConfigDocument_ReadFile_ScalarValues_KeepWrittenText`.

**ReadFile_NullEntries_StayNull**: Verifies that a null entry of a list (`~`, `null`, `Null`,
`NULL`, or an empty entry) stays null at its position.
This scenario is tested by `ConfigDocument_ReadFile_NullEntries_StayNull`.

**ReadFile_RepeatedKey_KeepsLastValue**: Verifies that a key written twice keeps its last
value, including a null.
This scenario is tested by `ConfigDocument_ReadFile_RepeatedKey_KeepsLastValue`.

**ReadFile_AnchorsAndAliases_AreResolved**: Verifies that an aliased list and an aliased
scalar are read as the nodes of their anchors, and that an alias of a null is an empty list.
This scenario is tested by `ConfigDocument_ReadFile_AnchorsAndAliases_AreResolved` and
`ConfigDocument_ReadFile_AliasOfNull_IsEmptyList`.

**ReadFile_SupportedTags_GiveTheirText**: Verifies the text of the entries with the tags
`!!str`, `!!int`, `!!float`, `!!bool`, `!!timestamp`, and `!!map`, that a null is null
whatever its supported tag, and that a tag on a key is ignored.
This scenario is tested by `ConfigDocument_ReadFile_SupportedTags_GiveTheirText`,
`ConfigDocument_ReadFile_TaggedNull_IsNull`, and `ConfigDocument_ReadFile_TaggedKeys_AreRead`.

**ReadFile_NoContent_ReportsNullDocument**: Verifies that an empty file, a file with only
white space, a comment, a document marker, a null, or an anchor reports that the document
is null.
This scenario is tested by `ConfigDocument_ReadFile_NoContent_ReportsNullDocument`.

**ReadFile_InvalidContent_IsRefusedWithReasonAndPosition**: Verifies that an unknown or
differently cased key, a merge key, an alias of an anchor that is not defined earlier, an
alias or collection used as a key, a second document, a document that is not a mapping, a
list that is not a sequence, an entry that is not a scalar, a tag that is not supported, and
a text that does not match its tag are each refused with the reason and the one-based line
and column of the problem.
This scenario is tested by `ConfigDocument_ReadFile_InvalidContent_IsRefusedWithReasonAndPosition`
and `ConfigDocument_ReadFile_MergeKey_IsNotExpanded`.

**ReadFile_SyntaxError_ReportsFileAndKeepsParserException**: Verifies that a flow sequence
that is never closed throws `InvalidOperationException` whose message names the file and whose
inner exception is the parser exception with the position of the error.
This scenario is tested by `ConfigDocument_ReadFile_SyntaxError_ReportsFileAndKeepsParserException`.

**ReadFile_Limits_AreRefused**: Verifies that flow sequences nested 64, 65, 5000, and 200000
levels deep, and a mapping nested 70 levels deep, are refused as an ordinary exception and
do not end the process; that ten levels of aliases that would expand to ten billion scalars
are refused at once; and that a control character is refused.
This scenario is tested by `ConfigDocument_ReadFile_NestingBeyondLimit_IsRefusedWithoutOverflow`,
`ConfigDocument_ReadFile_DeepUnknownKey_ReportsNestingLimit`,
`ConfigDocument_ReadFile_AliasBomb_IsRefusedWithoutExpansion`, and
`ConfigDocument_ReadFile_ControlCharacter_Throws`.

**ReadFile_TestDataFiles_AreRead**: Verifies that the configuration of the help examples is
read and that the misspelled example is refused.
This scenario is tested by `ConfigDocument_ReadFile_TestDataFiles_AreRead`.
