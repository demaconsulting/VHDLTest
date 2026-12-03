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
/// Subsystem tests for the Utilities subsystem
/// </summary>
public class UtilitiesSubsystemTests
{
    /// <summary>
    /// Test that an output file can be written into a folder that did not exist before
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile()
    {
        // Arrange: an output file below a missing folder
        var root = Path.Combine(Path.GetTempPath(), $"utilities_{Guid.NewGuid():N}");
        var filePath = Path.Combine(root, "reports", "output.txt");
        try
        {
            // Act: prepare the folder and write the file the way every output writer does
            PathHelpers.CreateParentDirectory(filePath);
            File.WriteAllText(filePath, "content");

            // Assert: the file was written into the new folder
            Assert.Equal("content", File.ReadAllText(filePath));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }
}
