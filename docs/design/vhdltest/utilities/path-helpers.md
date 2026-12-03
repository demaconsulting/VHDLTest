### PathHelpers

#### Purpose

`PathHelpers` is a static internal class that makes output files work when their folder does not
exist yet, and gives every caller the same classification of file write failures.

#### Data Model

None. The class is stateless.

#### Methods

**`CreateParentDirectory(string filePath)`**

- Rejects a null path with `ArgumentNullException` and an empty or blank path with
  `ArgumentException` (`ArgumentException.ThrowIfNullOrWhiteSpace`).
- Resolves the full path with `Path.GetFullPath` and takes its folder with
  `Path.GetDirectoryName`. A root path has no folder, so the method returns.
- Calls `Directory.CreateDirectory`, which creates every missing folder on the path and does
  nothing when the folder exists.
- Lets `IOException`, `UnauthorizedAccessException`, `ArgumentException`, and
  `NotSupportedException` propagate to the caller.

**`IsFileWriteError(Exception ex)`**

- Returns `true` for `IOException` (and its subclasses such as `DirectoryNotFoundException`),
  `UnauthorizedAccessException`, `ArgumentException`, and `NotSupportedException`; otherwise
  `false`.

#### Interactions

- **Context** calls `CreateParentDirectory` before it opens the `--log` file and uses
  `IsFileWriteError` to wrap a failure in an `InvalidOperationException` naming the file.
- **TestResults** calls `CreateParentDirectory` in `SaveResults` before it writes the results file.
- **Validation** uses `IsFileWriteError` to report a results file that cannot be written.
- **Program** uses `IsFileWriteError` inside `IsExpectedError`.
