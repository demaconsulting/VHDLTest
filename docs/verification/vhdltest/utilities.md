## Utilities

### Verification Approach

The Utilities subsystem contains a single unit, `PathHelpers`. It is verified by the subsystem
test in `test/DEMAConsulting.VHDLTest.Tests/Utilities/UtilitiesSubsystemTests.cs`, which prepares
a missing folder and writes a file into it the way every output writer does, and by the unit tests
of `PathHelpers`.

### Test Environment

The standard test environment is sufficient. The tests use unique folders under the system
temporary folder and delete them afterwards.

### Acceptance Criteria

- All tests in `UtilitiesSubsystemTests.cs` and `PathHelpersTests.cs` pass with zero failures.

### Test Scenarios

**OutputFileWorkflow_MissingFolder**: Verifies that an output file can be written into a folder
that did not exist before, once `CreateParentDirectory` has prepared it.
This scenario is tested by `UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile`.
