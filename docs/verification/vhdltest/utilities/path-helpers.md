### PathHelpers

#### Verification Approach

`PathHelpers` is verified by unit tests in
`test/DEMAConsulting.VHDLTest.Tests/Utilities/PathHelpersTests.cs`. The tests use unique folders
under the system temporary folder; failure cases use a path whose parent is an existing file.

#### Test Environment

The standard test environment is sufficient.

#### Acceptance Criteria

- All tests in `PathHelpersTests.cs` pass with zero failures.

#### Test Scenarios

**MissingFolder**: Verifies that every missing folder of the path is created and the file itself is
not. This scenario is tested by `PathHelpers_CreateParentDirectory_MissingFolder_CreatesFolder`.

**ExistingFolder**: Verifies that an existing folder and its contents are left as they are. This
scenario is tested by `PathHelpers_CreateParentDirectory_ExistingFolder_KeepsContents`.

**FolderIsFile**: Verifies that `IOException` is raised when a file has the folder's name. This
scenario is tested by `PathHelpers_CreateParentDirectory_FolderIsFile_ThrowsIOException`.

**NullPath**: Verifies that a null path raises `ArgumentNullException`. This scenario is tested by
`PathHelpers_CreateParentDirectory_NullPath_ThrowsArgumentNullException`.

**EmptyPath**: Verifies that an empty or blank path raises `ArgumentException`. This scenario is
tested by `PathHelpers_CreateParentDirectory_EmptyPath_ThrowsArgumentException`.

**FileWriteErrors**: Verifies that file-system and malformed-path exceptions are classified as file
write failures. This scenario is tested by `PathHelpers_IsFileWriteError_FileSystemErrors_ReturnsTrue`.

**OtherErrors**: Verifies that other exceptions are not classified as file write failures. This
scenario is tested by `PathHelpers_IsFileWriteError_OtherErrors_ReturnsFalse`.
