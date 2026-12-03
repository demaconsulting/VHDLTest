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

using DEMAConsulting.VHDLTest.Cli;

namespace DEMAConsulting.VHDLTest.Tests.Cli;

/// <summary>
/// Subsystem integration tests for the Cli subsystem.
/// These tests verify that <see cref="Context"/>, <see cref="ConfigDocument"/>, and
/// <see cref="Options"/> work together as a complete command-line configuration pipeline,
/// and that <see cref="HelpCommand"/> answers the built-in help command.
/// </summary>
[Collection("ConsoleTests")]
public class CliSubsystemTests
{
    /// <summary>
    /// Configuration file name
    /// </summary>
    private const string ConfigFile = "cli-subsystem-test.yaml";

    /// <summary>
    /// Configuration file contents
    /// </summary>
    private const string ConfigContent =
        """
        files:
        - src/design.vhd
        - src/testbench.vhd

        tests:
        - test_entity
        """;

    /// <summary>
    /// Test that command-line arguments, config file loading, and options parsing
    /// work together to produce a correctly configured Options object.
    /// </summary>
    [Fact]
    public void CliSubsystem_ParseArgsAndLoadConfig_WithValidConfig_ProducesCorrectOptions()
    {
        try
        {
            // Arrange - write a valid config file
            File.WriteAllText(ConfigFile, ConfigContent);

            // Act - run the full Cli pipeline: args -> Context -> Options
            using var context = Context.Create(["-c", ConfigFile, "--verbose"]);
            var options = Options.Parse(context);

            // Assert - verify the subsystem produced the correct options
            Assert.True(context.Verbose);
            Assert.Equal(ConfigFile, context.ConfigFile);
            Assert.NotNull(options);
            Assert.Equal(2, options.Config.Files.Length);
            Assert.Equal("src/design.vhd", options.Config.Files[0]);
            Assert.Equal("src/testbench.vhd", options.Config.Files[1]);
            Assert.Single(options.Config.Tests);
            Assert.Equal("test_entity", options.Config.Tests[0]);
            Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(ConfigFile)), options.WorkingDirectory);
        }
        finally
        {
            File.Delete(ConfigFile);
        }
    }

    /// <summary>
    /// Test that the Cli subsystem correctly propagates a missing config file error
    /// through the Context and Options pipeline.
    /// </summary>
    [Fact]
    public void CliSubsystem_ParseArgsAndLoadConfig_WithMissingConfig_ThrowsFileNotFoundException()
    {
        // Arrange - create context specifying a non-existent config file
        using var context = Context.Create(["-c", "missing-config.yaml"]);

        // Act & Assert - verify the subsystem surfaces the missing file error from Options.Parse
        Assert.Throws<FileNotFoundException>(() => Options.Parse(context));
    }

    /// <summary>
    /// Test that the Cli subsystem throws InvalidOperationException when an unrecognized
    /// flag is passed to Context.Create.
    /// </summary>
    [Fact]
    public void CliSubsystem_InvalidFlag_ThrowsInvalidOperationException()
    {
        // Arrange - no setup required; the unrecognized flag is passed directly to the act step

        // Act & Assert - verify the subsystem throws for an unrecognized flag
        Assert.Throws<InvalidOperationException>(() => Context.Create(["--unrecognized-flag"]));
    }

    /// <summary>
    /// Test that the Cli subsystem throws InvalidOperationException when no config
    /// file path is specified and Options.Parse is called.
    /// </summary>
    [Fact]
    public void CliSubsystem_NullConfig_ThrowsInvalidOperationException()
    {
        // Arrange - create context without specifying any config file
        using var context = Context.Create([]);

        // Act & Assert - verify Options.Parse throws when no config file is specified
        Assert.Throws<InvalidOperationException>(() => Options.Parse(context));
    }

    /// <summary>
    /// Test that the help command prints a requested topic from the built-in help cards.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_TopicRequested_PrintsTopic()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for the command-line topic
        var answered = command.TryRun(["help", "command-line"], out var exitCode);

        // Assert: the topic card is printed and the exit code is success
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("# Command-line options", output.ToString());
    }
}
