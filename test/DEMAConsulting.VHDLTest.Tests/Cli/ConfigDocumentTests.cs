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
/// Tests for configuration documents
/// </summary>
public class ConfigDocumentTests
{
    /// <summary>
    /// Configuration file contents
    /// </summary>
    private const string ConfigContent =
        """
        files:
        - file1.vhd
        - file2.vhd

        tests:
        - test1
        - test2
        """;

    /// <summary>
    /// Test that passing null as the filename throws ArgumentNullException
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_NullFilename_ThrowsArgumentNullException()
    {
        // Act + Assert: passing null should throw ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => ConfigDocument.ReadFile(null!));
    }

    /// <summary>
    /// Test reading a missing configuration file
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_MissingFile_ThrowsFileNotFoundException()
    {
        // Act + Assert: reading a non-existent file should throw FileNotFoundException
        Assert.Throws<FileNotFoundException>(() => ConfigDocument.ReadFile("invalid-file"));
    }

    /// <summary>
    /// Test reading a valid configuration file
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_ValidFile_ReadsSuccessfully()
    {
        // Arrange: write a temporary config file
        var tempFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tempFile, ConfigContent);

            // Act: read the configuration
            var config = ConfigDocument.ReadFile(tempFile);

            // Assert: check the content
            Assert.NotNull(config);
            Assert.Equal(2, config.Files.Length);
            Assert.Equal("file1.vhd", config.Files[0]);
            Assert.Equal("file2.vhd", config.Files[1]);
            Assert.Equal(2, config.Tests.Length);
            Assert.Equal("test1", config.Tests[0]);
            Assert.Equal("test2", config.Tests[1]);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    /// <summary>
    /// Test reading a configuration file with null content (should throw InvalidOperationException)
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_NullDeserializationResult_ThrowsInvalidOperationException()
    {
        // Arrange: write a file that deserializes to null
        var invalidFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(invalidFile, "null\n");

            // Act + Assert: reading the file should throw InvalidOperationException
            Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(invalidFile));
        }
        finally
        {
            File.Delete(invalidFile);
        }
    }

    /// <summary>
    /// Test reading a configuration file with malformed YAML content
    /// (should throw InvalidOperationException, not a raw YamlException)
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_MalformedContent_ThrowsInvalidOperationException()
    {
        // Arrange: write a YAML file that cannot be deserialized into ConfigDocument
        var malformedFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(malformedFile, "key: : invalid\n");

            // Act + Assert: reading the file should throw InvalidOperationException (not YamlException)
            Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(malformedFile));
        }
        finally
        {
            File.Delete(malformedFile);
        }
    }

    /// <summary>
    /// Test that ConfigDocument returns empty arrays when YAML keys are absent
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_MissingKeys_ReturnsEmptyArrays()
    {
        // Arrange: write a YAML file with no 'files' or 'tests' keys
        var emptyFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(emptyFile, "{}\n");

            // Act: read the configuration
            var config = ConfigDocument.ReadFile(emptyFile);

            // Assert: verify empty arrays are returned for missing keys
            Assert.NotNull(config);
            Assert.Empty(config.Files);
            Assert.Empty(config.Tests);
        }
        finally
        {
            File.Delete(emptyFile);
        }
    }

    /// <summary>
    /// Test that ConfigDocument returns empty arrays when YAML list keys are explicitly set to null
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_ExplicitNullLists_ReturnsEmptyArrays()
    {
        // Arrange: write a YAML file with files and tests explicitly set to null
        var nullFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(nullFile, "files: null\ntests: null\n");

            // Act: read the configuration
            var config = ConfigDocument.ReadFile(nullFile);

            // Assert: verify empty arrays are returned for explicit null values
            Assert.NotNull(config);
            Assert.Empty(config.Files);
            Assert.Empty(config.Tests);
        }
        finally
        {
            File.Delete(nullFile);
        }
    }

    /// <summary>
    /// Writes YAML text to a temporary file, runs an action on the file path, and deletes the file
    /// </summary>
    /// <typeparam name="T">The type of the result of the action</typeparam>
    /// <param name="content">The YAML text to write</param>
    /// <param name="action">The action to run on the path of the file</param>
    /// <returns>The result of the action</returns>
    private static T WithFile<T>(string content, Func<string, T> action)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, content);
            return action(file);
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Reads a configuration document from YAML text
    /// </summary>
    /// <param name="content">The YAML text</param>
    /// <returns>The document</returns>
    private static ConfigDocument Read(string content) => WithFile(content, ConfigDocument.ReadFile);

    /// <summary>
    /// Reads YAML text that is not a valid configuration document and returns the exception that is thrown
    /// </summary>
    /// <param name="content">The YAML text</param>
    /// <returns>The exception thrown by ReadFile</returns>
    private static InvalidOperationException ReadInvalid(string content) =>
        WithFile(content, file => Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(file)));

    /// <summary>
    /// Test that a malformed document is reported with the name of the file and the exception of the parser
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_SyntaxError_ReportsFileAndKeepsParserException()
    {
        // Arrange: a flow sequence that is never closed
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, "files: [a\n");

            // Act: read the file
            var ex = Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(file));

            // Assert: the message names the file and the parser exception is the inner exception, with its position
            Assert.Equal($"Configuration document {file} is invalid", ex.Message);
            var inner = Assert.IsAssignableFrom<SharpYaml.YamlException>(ex.InnerException);
            Assert.Equal(1, inner.Start.Line);
            Assert.Equal(0, inner.Start.Column);
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Test that a document with no content reports a null document, as the file name is part of the message
    /// </summary>
    /// <param name="content">The YAML text with no content</param>
    [Theory]
    [InlineData("")]
    [InlineData("   \n\n")]
    [InlineData("# only a comment\n")]
    [InlineData("---\n")]
    [InlineData("~\n")]
    [InlineData("Null\n")]
    [InlineData("--- &a\n")]
    public void ConfigDocument_ReadFile_NoContent_ReportsNullDocument(string content)
    {
        // Act + Assert: the message says that the document is null
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllText(file, content);
            var ex = Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(file));
            Assert.Equal($"Configuration document {file} is null", ex.Message);
        }
        finally
        {
            File.Delete(file);
        }
    }

    /// <summary>
    /// Test that block and flow styles, quoted scalars, and an explicit document are all read
    /// </summary>
    /// <param name="content">The YAML text</param>
    [Theory]
    [InlineData("files: [a.vhd, 'b c.vhd', \"d\"]\ntests: [t]\n")]
    [InlineData("{files: [a.vhd, 'b c.vhd', \"d\"], tests: [t]}\n")]
    [InlineData("'files':\n  - a.vhd\n  - \"b c.vhd\"\n  - d\n\"tests\": [t]\n")]
    [InlineData("---\n# comment\nfiles:\n- a.vhd\n- 'b c.vhd'\n- d\ntests:\n- t\n...\n")]
    [InlineData("files: [a.vhd, 'b c.vhd', \"d\"]\r\ntests: [t]\r\n")]
    [InlineData("? files\n: [a.vhd, 'b c.vhd', d]\n? tests\n: [t]\n")]
    public void ConfigDocument_ReadFile_YamlStyles_AreRead(string content)
    {
        // Act: read the configuration
        var config = Read(content);

        // Assert: the same values whatever the style
        Assert.Equal(["a.vhd", "b c.vhd", "d"], config.Files);
        Assert.Equal(["t"], config.Tests);
    }

    /// <summary>
    /// Test that scalars keep the text that was written, whatever their type would be
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_ScalarValues_KeepWrittenText()
    {
        // Act: numbers, booleans, a date, a block scalar, and quoted null spellings
        var config = Read("files: [123, 0x10, 1.50, true, yes, 2001-12-14, 'null', '~', '']\ntests:\n- |\n  a\n  b\n- >\n  c\n  d\n");

        // Assert: every scalar is the text as written
        Assert.Equal(["123", "0x10", "1.50", "true", "yes", "2001-12-14", "null", "~", ""], config.Files);
        Assert.Equal(["a\nb\n", "c d\n"], config.Tests);
    }

    /// <summary>
    /// Test that an entry that is null stays null in the list, as it has always done
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_NullEntries_StayNull()
    {
        // Act: the null spellings, and an empty entry
        var config = Read("files:\n- a\n- ~\n- null\n- Null\n- NULL\n-\n- b\n");

        // Assert: each null entry keeps its position
        Assert.Equal(7, config.Files.Length);
        Assert.Equal("a", config.Files[0]);
        Assert.All(config.Files.Skip(1).Take(5), Assert.Null);
        Assert.Equal("b", config.Files[6]);
    }

    /// <summary>
    /// Test that a key that is repeated is an error at the second occurrence, whatever the values are
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_RepeatedKey_IsRefusedAtTheSecondOccurrence()
    {
        // Act: tests is repeated with a null, after files
        var ex = ReadInvalid("files: [a]\ntests: [c]\ntests: ~\n");

        // Assert: the reason and the position of the second occurrence
        Assert.Contains("Duplicate key (line 3, column 1)", ex.InnerException!.Message);
    }

    /// <summary>
    /// Test that anchors and aliases are resolved, for a list and for a scalar
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_AnchorsAndAliases_AreResolved()
    {
        // Act: a list that is aliased as the other list, and a scalar that is aliased inside a list
        var config = Read("files: &x [a, b, &t c, *t]\ntests: *x\n");

        // Assert: the aliases stand for the nodes of their anchors
        Assert.Equal(["a", "b", "c", "c"], config.Files);
        Assert.Equal(["a", "b", "c", "c"], config.Tests);
    }

    /// <summary>
    /// Test that an alias of a null is a null list
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_AliasOfNull_IsEmptyList()
    {
        // Act: tests is an alias of a null value
        var config = Read("files: &n ~\ntests: *n\n");

        // Assert: both are empty
        Assert.Empty(config.Files);
        Assert.Empty(config.Tests);
    }

    /// <summary>
    /// Test that the aliases of a document that would expand to billions of nodes are refused without being expanded
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_AliasBomb_IsRefusedWithoutExpansion()
    {
        // Arrange: the entries of files are ten levels of lists, each holding ten aliases of the level before, so
        // that expanding the aliases would give ten billion scalars
        var entries = new List<string> { "&x0 [a, a, a, a, a, a, a, a, a, a]" };
        for (var i = 1; i < 10; i++)
        {
            entries.Add($"&x{i} [{string.Join(", ", Enumerable.Repeat($"*x{i - 1}", 10))}]");
        }

        // Act + Assert: refused at the first entry, which is not a scalar, and at once, as no alias is expanded
        var ex = ReadInvalid($"files: [{string.Join(", ", entries)}]\n");
        Assert.Contains("A list entry must be a scalar", ex.InnerException!.Message);
    }

    /// <summary>
    /// Test that content that is not a valid configuration document is refused, with the reason and the one-based
    /// position that identify the problem
    /// </summary>
    /// <param name="content">The YAML text</param>
    /// <param name="expected">The text that the reason must contain</param>
    [Theory]

    // A key that is not files or tests, which is case sensitive; a merge key is such a key, and is not expanded
    [InlineData("files: [a]\nextra: 1\n", "Property 'extra' is not a configuration property (line 2, column 1)")]
    [InlineData("Files: [a]\n", "Property 'Files'")]
    [InlineData("tests: [a]\nTESTS: [b]\n", "Property 'TESTS'")]
    [InlineData("test: [a]\n", "Property 'test'")]
    [InlineData("1: a\n", "Property '1'")]
    [InlineData("~: a\n", "Property '~'")]
    [InlineData("extra:\n", "Property 'extra'")]
    [InlineData("<<: {files: [a]}\n", "Property '<<'")]
    [InlineData("x: &d {files: [a]}\n<<: *d\n", "Property 'x'")]
    [InlineData("base: &b {files: [a]}\nfiles: [a]\n", "Property 'base'")]

    // A key that is repeated, plain, quoted or explicit, at its second occurrence
    [InlineData("files: [a]\nfiles: [b]\n", "Duplicate key (line 2, column 1)")]
    [InlineData("files: [a]\n'files': [b]\n", "Duplicate key (line 2, column 1)")]
    [InlineData("{files: [a], tests: [b], files: [c]}\n", "Duplicate key (line 1, column 26)")]
    [InlineData("files: ~\n? files\n: ~\n", "Duplicate key (line 2, column 3)")]

    // An alias of an anchor that is not defined earlier
    [InlineData("files: *nope\n", "line 1, column 8")]
    [InlineData("files: [*x, &x a]\n", "line 1, column 9")]
    [InlineData("files: &x [*x]\n", "line 1, column 12")]

    // A key that is an alias, whatever it refers to, or a collection
    [InlineData("&k files: [a]\n*k : [b]\n", "A key must be a scalar (line 2, column 1)")]
    [InlineData("files: [&x a]\n*x : [b]\n", "A key must be a scalar (line 2, column 1)")]
    [InlineData("*k : [b]\n", "A key must be a scalar (line 1, column 1)")]
    [InlineData("? [files]\n: [a]\n", "A key must be a scalar")]
    [InlineData("? {files: 1}\n: [a]\n", "A key must be a scalar")]

    // A second document, even an empty one
    [InlineData("files: [a]\n---\nfiles: [b]\n", "must hold one YAML document (line 2, column 1)")]
    [InlineData("files: [a]\n---\n", "must hold one YAML document")]
    [InlineData("files: [a]\n...\n---\nfiles: [b]\n", "must hold one YAML document")]
    [InlineData("---\n---\nfiles: [a]\n", "must hold one YAML document")]

    // A document that is not a mapping
    [InlineData("- a\n", "The configuration document must be a mapping (line 1, column 1)")]
    [InlineData("[]\n", "The configuration document must be a mapping")]
    [InlineData("hello\n", "The configuration document must be a mapping")]
    [InlineData("''\n", "The configuration document must be a mapping")]
    [InlineData("42\n", "The configuration document must be a mapping")]
    [InlineData("!!seq [files]\n", "The configuration document must be a mapping")]

    // A list that is not a sequence, or an entry that is not a scalar
    [InlineData("files: a.vhd\n", "A list must be a sequence (line 1, column 8)")]
    [InlineData("files: 5\n", "A list must be a sequence")]
    [InlineData("files: ''\n", "A list must be a sequence")]
    [InlineData("files: 'null'\n", "A list must be a sequence")]
    [InlineData("files: |\n  a\n", "A list must be a sequence")]
    [InlineData("files: {a: b}\n", "A list must be a sequence")]
    [InlineData("files: !!map {a: b}\n", "A list must be a sequence")]
    [InlineData("tests: true\n", "A list must be a sequence")]
    [InlineData("files: [[a]]\n", "A list entry must be a scalar (line 1, column 9)")]
    [InlineData("files: [{a: b}]\n", "A list entry must be a scalar")]
    [InlineData("files: [!!map {a: b}]\n", "A list entry must be a scalar (line 1, column 9)")]
    [InlineData("files: [!!seq [a]]\n", "A list entry must be a scalar")]
    [InlineData("tests:\n- - a\n", "A list entry must be a scalar (line 2, column 3)")]

    // A tag that is outside the Core schema, even on a null, a key, a collection or the document
    [InlineData("files: [!custom a]\n", "Encountered an unresolved tag '!custom' (line 1, column 9)")]
    [InlineData("files: [!custom ~]\n", "Encountered an unresolved tag '!custom'")]
    [InlineData("files: !custom [a]\n", "Encountered an unresolved tag '!custom' (line 1, column 8)")]
    [InlineData("!custom {files: [a]}\n", "Encountered an unresolved tag '!custom' (line 1, column 1)")]
    [InlineData("&k !custom files: [a]\n", "Encountered an unresolved tag '!custom'")]
    [InlineData("files: [!!binary YQ==]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:binary'")]
    [InlineData("files: [!!set {}]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:set'")]
    [InlineData("files: [!!timestamp 2001-12-15]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp' (line 1, column 9)")]
    [InlineData("files: [!!timestamp 2001-12-15T02:59:43]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp'")]
    [InlineData("files: [!!timestamp abc]\n", "Encountered an unresolved tag 'tag:yaml.org,2002:timestamp'")]
    [InlineData("%TAG !e! tag:example.com,2000:\n---\nfiles: [!e!x a]\n", "Encountered an unresolved tag 'tag:example.com,2000:x'")]

    // A Core tag that does not match the value that it is written on
    [InlineData("files: [!!int abc]\n", "The tag 'tag:yaml.org,2002:int' does not match the value (line 1, column 9)")]
    [InlineData("files: [!!int 1.5]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int '']\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int 1_000]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int 010x]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int 0b11]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int 12:30]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!int ~]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    [InlineData("files: [!!bool yes]\n", "The tag 'tag:yaml.org,2002:bool' does not match the value")]
    [InlineData("files: [!!bool Off]\n", "The tag 'tag:yaml.org,2002:bool' does not match the value")]
    [InlineData("files: [!!bool y]\n", "The tag 'tag:yaml.org,2002:bool' does not match the value")]
    [InlineData("files: [!!bool maybe]\n", "The tag 'tag:yaml.org,2002:bool' does not match the value")]
    [InlineData("files:\n- !!bool |+\n  true\n\n", "The tag 'tag:yaml.org,2002:bool' does not match the value")]
    [InlineData("files: [!!float abc]\n", "The tag 'tag:yaml.org,2002:float' does not match the value")]
    [InlineData("files: [!!float 1_0.5]\n", "The tag 'tag:yaml.org,2002:float' does not match the value")]
    [InlineData("files: [!!null x]\n", "The tag 'tag:yaml.org,2002:null' does not match the value")]
    [InlineData("files: [!!null 'a']\n", "The tag 'tag:yaml.org,2002:null' does not match the value")]
    [InlineData("files: [!!map x]\n", "The tag 'tag:yaml.org,2002:map' does not match the value")]
    [InlineData("files: [!!seq x]\n", "The tag 'tag:yaml.org,2002:seq' does not match the value")]
    [InlineData("files: !!str [a]\n", "The tag 'tag:yaml.org,2002:str' does not match the value (line 1, column 8)")]
    [InlineData("files: !!map [a]\n", "The tag 'tag:yaml.org,2002:map' does not match the value")]
    [InlineData("!!seq {files: [a]}\n", "The tag 'tag:yaml.org,2002:seq' does not match the value (line 1, column 1)")]
    [InlineData("!!int files: [a]\n", "The tag 'tag:yaml.org,2002:int' does not match the value")]
    public void ConfigDocument_ReadFile_InvalidContent_IsRefusedWithReasonAndPosition(string content, string expected)
    {
        // Act
        var ex = ReadInvalid(content);

        // Assert: the reason says what is wrong, and where
        Assert.Contains(expected, ex.InnerException!.Message);
    }

    /// <summary>
    /// Test that a Core tag that fits its value is accepted and the text is kept as written
    /// </summary>
    /// <param name="item">The tagged entry</param>
    /// <param name="expected">The text of the entry</param>
    [Theory]
    [InlineData("!!str 1", "1")]
    [InlineData("!!str true", "true")]
    [InlineData("!!str yes", "yes")]
    [InlineData("!!str 0x10", "0x10")]
    [InlineData("!!str ''", "")]
    [InlineData("!!str", "")]
    [InlineData("!!int 5", "5")]
    [InlineData("!!int -5", "-5")]
    [InlineData("!!int 010", "010")]
    [InlineData("!!int 0o17", "0o17")]
    [InlineData("!!int 0x1F", "0x1F")]
    [InlineData("!!float 1e3", "1e3")]
    [InlineData("!!float .inf", ".inf")]
    [InlineData("!!float -.INF", "-.INF")]
    [InlineData("!!float .nan", ".nan")]
    [InlineData("!!float 0.5", "0.5")]
    [InlineData("!!float 5", "5")]
    [InlineData("!!bool true", "true")]
    [InlineData("!!bool FALSE", "FALSE")]
    [InlineData("!<tag:yaml.org,2002:str> x", "x")]
    public void ConfigDocument_ReadFile_CoreTagsThatFit_KeepWrittenText(string item, string expected)
    {
        // Act
        var config = Read($"files:\n- {item}\n");

        // Assert
        Assert.Equal([expected], config.Files);
    }

    /// <summary>
    /// Test that a null is null with the tag of a null, and that the tag of a string makes it text
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_TaggedNull_IsNullOnlyWithNullTag()
    {
        // Act: nulls with the null tag, and null spellings with the string tag
        var config = Read("files: [!!null ~, !!null null, !!null '', !!null, !!str null, !!str ~]\ntests: !!null null\n");

        // Assert: the null tag gives null and the string tag gives the text
        Assert.Equal(6, config.Files.Length);
        Assert.All(config.Files.Take(4), Assert.Null);
        Assert.Equal("null", config.Files[4]);
        Assert.Equal("~", config.Files[5]);
        Assert.Empty(config.Tests);
    }

    /// <summary>
    /// Test that the Core tags of a collection and of a key are accepted when they fit
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_CoreTagsOnCollectionsAndKeys_AreAccepted()
    {
        // Act
        var config = Read("!!map {!!str files: !!seq [a], tests: !!seq [b]}\n");

        // Assert
        Assert.Equal(["a"], config.Files);
        Assert.Equal(["b"], config.Tests);
    }

    /// <summary>
    /// Test that text nested beyond the limit is refused, without exhausting the stack
    /// </summary>
    /// <param name="depth">The number of nested flow sequences</param>
    [Theory]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(5000)]
    [InlineData(200000)]
    public void ConfigDocument_ReadFile_NestingBeyondLimit_IsRefusedWithoutOverflow(int depth)
    {
        // Arrange: nested flow sequences as the value of files
        var content = "files: " + new string('[', depth) + new string(']', depth) + "\n";

        // Act + Assert: an ordinary error, not the end of the process
        var ex = ReadInvalid(content);
        Assert.NotNull(ex.InnerException);
    }

    /// <summary>
    /// Test that the nesting limit is reported by the parser with a position, for unknown keys too
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_DeepUnknownKey_ReportsNestingLimit()
    {
        // Arrange: an unknown key nested 70 levels deep
        var content = "a: " + string.Concat(Enumerable.Repeat("{b: ", 70)) + "1" + new string('}', 70) + "\n";

        // Act + Assert: the document is refused as nested too deep, before its keys are read
        var ex = ReadInvalid(content);
        Assert.IsAssignableFrom<SharpYaml.YamlException>(ex.InnerException);
    }

    /// <summary>
    /// Test that a character outside the YAML character set is refused
    /// </summary>
    /// <param name="character">The character</param>
    [Theory]
    [InlineData('\u0001')]
    [InlineData('\u007f')]
    [InlineData((char)0xFFFE)]
    public void ConfigDocument_ReadFile_ControlCharacter_Throws(char character)
    {
        // Act + Assert
        var ex = ReadInvalid($"files: [a{character}b]\n");
        Assert.IsAssignableFrom<SharpYaml.YamlException>(ex.InnerException);
    }

    /// <summary>
    /// Test that a key that is a merge key is an ordinary unknown key, as no merge is made
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_MergeKey_IsNotExpanded()
    {
        // Act + Assert: the merge key is refused as an unknown key, so its mapping is not merged in
        var ex = ReadInvalid("x: &d {files: [a]}\n<<: *d\n");
        Assert.Contains("Property 'x'", ex.InnerException!.Message);
    }

    /// <summary>
    /// Test that the sample configuration files that ship with the tool are read
    /// </summary>
    [Fact]
    public void ConfigDocument_ReadFile_TestDataFiles_AreRead()
    {
        // Act: the configuration used by the help examples
        var path = Path.Combine(AppContext.BaseDirectory, "TestData", "HelpExamples", "tests.yaml");
        var config = ConfigDocument.ReadFile(path);

        // Assert: six sources and four test benches
        Assert.Equal(6, config.Files.Length);
        Assert.Equal(4, config.Tests.Length);

        // Act + Assert: the misspelled example has an unknown key
        var misspelled = Path.Combine(AppContext.BaseDirectory, "TestData", "HelpExamples", "misspelled.yaml");
        Assert.Throws<InvalidOperationException>(() => ConfigDocument.ReadFile(misspelled));
    }
}
