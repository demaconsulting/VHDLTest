## Utilities

![Utilities Structure](UtilitiesView.svg)

The Utilities subsystem holds helper functions that the other subsystems share.

### Overview

The Utilities subsystem contains a single unit, `PathHelpers`, which prepares the folder of an
output file and classifies the exceptions of a file write. Every unit that writes an output file
uses it: `Context` for the `--log` file, `TestResults` for the `--results` file, and the callers
that report a file that cannot be written (`Program` and `Validation`).

### Interfaces

**PathHelpersApi**: The internal in-process .NET API of the Utilities subsystem.

- *Type*: in-process .NET internal API.
- *Role*: Provider.
- *Contract*: `PathHelpers.CreateParentDirectory(string filePath)` creates every missing folder of
  the file path; `PathHelpers.IsFileWriteError(Exception ex)` returns `true` for the exceptions a
  file write can raise because of the path or the file system.
- *Constraints*: Not thread-safe against a concurrent delete of the same folder.

### Design

1. Before a unit opens or writes an output file, it calls `CreateParentDirectory` with the file
   path. The helper resolves the full path, takes its folder, and creates it with all missing
   parent folders; an existing folder is left as it is.
2. A folder that cannot be created raises `IOException` (for example when a file has the folder's
   name) or `UnauthorizedAccessException`; a malformed path raises `ArgumentException` or
   `NotSupportedException`.
3. The callers catch these exceptions with `IsFileWriteError` and report them as an `Error:` line
   with exit code 1 (see the system design for the `--silent` and `--log` rule).
