// Copyright (c) 2023 DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DEMAConsulting.VHDLTest.Utilities;

namespace DEMAConsulting.VHDLTest.Tests.Utilities;

/// <summary>
/// Tests for the PathHelpers class
/// </summary>
public class PathHelpersTests
{
    /// <summary>
    /// Test that CreateParentDirectory creates every missing folder of an output file path
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_MissingFolder_CreatesFolder()
    {
        // Arrange: a file path two missing folders below a unique temporary folder
        var root = Path.Combine(Path.GetTempPath(), $"path_helpers_{Guid.NewGuid():N}");
        var filePath = Path.Combine(root, "a", "b", "output.trx");
        try
        {
            // Act: create the folder of the file
            PathHelpers.CreateParentDirectory(filePath);

            // Assert: the folder exists and the file itself was not created
            Assert.True(Directory.Exists(Path.Combine(root, "a", "b")));
            Assert.False(File.Exists(filePath));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    /// <summary>
    /// Test that CreateParentDirectory leaves an existing folder and its contents as they are
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_ExistingFolder_KeepsContents()
    {
        // Arrange: an existing folder holding a file
        var root = Path.Combine(Path.GetTempPath(), $"path_helpers_{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        var existing = Path.Combine(root, "existing.txt");
        File.WriteAllText(existing, "keep");
        try
        {
            // Act: create the folder of another file in the same folder
            PathHelpers.CreateParentDirectory(Path.Combine(root, "output.trx"));

            // Assert: the existing file is unchanged
            Assert.Equal("keep", File.ReadAllText(existing));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>
    /// Test that CreateParentDirectory throws IOException when a file has the folder's name
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_FolderIsFile_ThrowsIOException()
    {
        // Arrange: a path whose parent folder is an existing file
        var blocker = Path.GetTempFileName();
        try
        {
            var filePath = Path.Combine(blocker, "output.trx");

            // Act / Assert: the folder cannot be created
            Assert.ThrowsAny<IOException>(() => PathHelpers.CreateParentDirectory(filePath));
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    /// <summary>
    /// Test that CreateParentDirectory throws ArgumentNullException for a null path
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_NullPath_ThrowsArgumentNullException()
    {
        // Act / Assert: a null path is a programming error
        Assert.Throws<ArgumentNullException>(() => PathHelpers.CreateParentDirectory(null!));
    }

    /// <summary>
    /// Test that CreateParentDirectory throws ArgumentException for an empty or blank path
    /// </summary>
    [Fact]
    public void PathHelpers_CreateParentDirectory_EmptyPath_ThrowsArgumentException()
    {
        // Act / Assert: an empty or blank path names no file
        Assert.Throws<ArgumentException>(() => PathHelpers.CreateParentDirectory(""));
        Assert.Throws<ArgumentException>(() => PathHelpers.CreateParentDirectory("   "));
    }

    /// <summary>
    /// Test that IsFileWriteError accepts file-system and malformed-path errors
    /// </summary>
    [Fact]
    public void PathHelpers_IsFileWriteError_FileSystemErrors_ReturnsTrue()
    {
        // Act / Assert: file-system and path errors are expected file write failures
        Assert.True(PathHelpers.IsFileWriteError(new IOException("io")));
        Assert.True(PathHelpers.IsFileWriteError(new DirectoryNotFoundException("missing")));
        Assert.True(PathHelpers.IsFileWriteError(new UnauthorizedAccessException("denied")));
        Assert.True(PathHelpers.IsFileWriteError(new ArgumentException("bad path")));
        Assert.True(PathHelpers.IsFileWriteError(new NotSupportedException("bad format")));
    }

    /// <summary>
    /// Test that IsFileWriteError rejects exceptions that are not file write failures
    /// </summary>
    [Fact]
    public void PathHelpers_IsFileWriteError_OtherErrors_ReturnsFalse()
    {
        // Act / Assert: other exceptions are not file write failures
        Assert.False(PathHelpers.IsFileWriteError(new InvalidOperationException("operation")));
        Assert.False(PathHelpers.IsFileWriteError(new NullReferenceException("bug")));
    }
}
