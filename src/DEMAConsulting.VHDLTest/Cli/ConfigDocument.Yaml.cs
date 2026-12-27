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

using System.Globalization;
using SharpYaml;
using SharpYaml.Events;

namespace DEMAConsulting.VHDLTest.Cli;

/// <summary>
///     The part of <see cref="ConfigDocument"/> that reads the YAML text with SharpYaml.
/// </summary>
/// <remarks>
///     <para>
///         Kept in its own file so that everything that depends on how SharpYaml reads text is in one place:
///         the fixed nesting limit, the document, key and tag checks, and the conversion of a scalar to the
///         text that the configuration holds. The rest of the class only holds the result.
///     </para>
///     <para>
///         The text is read as parsing events and never deserialized into a node tree by the library, so an
///         alias is never expanded: an alias stands for the node of its anchor and a deeply aliased document
///         costs no more than its text. The parser enforces a nesting limit of
///         <see cref="MaxNestingDepth"/> levels, so a document nested deeper is reported with its position
///         instead of overflowing the stack. An alias is not a <see cref="NodeEvent"/> in SharpYaml, so it is
///         handled explicitly, as a value and as a mapping key.
///     </para>
///     <para>
///         The rules are the ones that the configuration has always had: one document; a mapping with the keys
///         <c>files</c> and <c>tests</c> only (a repeated key keeps its last value); each value a sequence of
///         scalars, or null; a null spelling (<c>null</c>, <c>~</c>, an empty value) is null; the explicit tags
///         <c>!!str</c>, <c>!!int</c>, <c>!!float</c>, <c>!!bool</c> and <c>!!timestamp</c> are accepted on a
///         scalar and every other tag is refused. Failures are reported as exceptions with a one-based position,
///         and <see cref="ReadFile"/> wraps them. The class holds no state and is thread-safe.
///     </para>
/// </remarks>
public partial class ConfigDocument
{
    /// <summary>
    ///     The fixed nesting limit, in levels of mappings and sequences.
    /// </summary>
    private const int MaxNestingDepth = 64;

    /// <summary>
    ///     The YAML key of <see cref="Files"/>.
    /// </summary>
    private const string FilesKey = "files";

    /// <summary>
    ///     The YAML key of <see cref="Tests"/>.
    /// </summary>
    private const string TestsKey = "tests";

    /// <summary>
    ///     The tag of a string, as the parser expands <c>!!str</c>.
    /// </summary>
    private const string StrTag = "tag:yaml.org,2002:str";

    /// <summary>
    ///     The tag of an integer, as the parser expands <c>!!int</c>.
    /// </summary>
    private const string IntTag = "tag:yaml.org,2002:int";

    /// <summary>
    ///     The tag of a floating point number, as the parser expands <c>!!float</c>.
    /// </summary>
    private const string FloatTag = "tag:yaml.org,2002:float";

    /// <summary>
    ///     The tag of a boolean, as the parser expands <c>!!bool</c>.
    /// </summary>
    private const string BoolTag = "tag:yaml.org,2002:bool";

    /// <summary>
    ///     The tag of a timestamp, as the parser expands <c>!!timestamp</c>.
    /// </summary>
    private const string TimestampTag = "tag:yaml.org,2002:timestamp";

    /// <summary>
    ///     The tag of a mapping, as the parser expands <c>!!map</c>.
    /// </summary>
    private const string MapTag = "tag:yaml.org,2002:map";

    /// <summary>
    ///     The text that a mapping with the <c>!!map</c> tag stands for in a list of files or tests.
    /// </summary>
    private const string CollectionText = "(Collection)";

    /// <summary>
    ///     The number format of a YAML number: a point for the decimal separator, an underscore for the group
    ///     separator, and the YAML spellings of infinity and not-a-number.
    /// </summary>
    private static readonly NumberFormatInfo YamlNumberFormat = new()
    {
        NumberDecimalSeparator = ".",
        NumberGroupSeparator = "_",
        NumberGroupSizes = [3],
        NumberDecimalDigits = 99,
        NaNSymbol = ".nan",
        PositiveInfinitySymbol = ".inf",
        NegativeInfinitySymbol = "-.inf",
    };

    /// <summary>
    ///     Reads the YAML text into a configuration document.
    /// </summary>
    /// <remarks>Stateless and thread-safe.</remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>The document, or null when the text holds no document or a null document.</returns>
    /// <exception cref="YamlException">Thrown when the text is not valid YAML or is nested too deeply.</exception>
    /// <exception cref="InvalidDataException">
    ///     Thrown when the text is valid YAML but is not a configuration document.
    /// </exception>
    private static ConfigDocument? ParseYaml(string yaml)
    {
        // Read the first (and only) document as a tree of nodes
        var root = ReadDocument(yaml);
        if (root is null)
        {
            return null;
        }

        // A scalar document is either null or not a mapping
        if (root is ScalarNode scalar)
        {
            return ConvertScalar(scalar) is null
                ? null
                : throw Fail(root.Start, "The configuration document must be a mapping");
        }

        // Anything else than a plain mapping is refused; an explicit tag on the mapping is not supported
        if (root is not MappingNode { Tag.Length: 0 } mapping)
        {
            throw Fail(root.Start, "The configuration document must be a mapping");
        }

        var doc = new ConfigDocument();
        foreach (var (key, value) in mapping.Entries)
        {
            // A key must be a scalar; an alias or a collection used as a key is refused
            if (key is not ScalarNode keyScalar)
            {
                throw Fail(key.Start, "A key must be a scalar");
            }

            // Only the two known keys are accepted; a repeated key keeps its last value
            switch (keyScalar.Text)
            {
                case FilesKey:
                    doc.Files = ReadList(value);
                    break;

                case TestsKey:
                    doc.Tests = ReadList(value);
                    break;

                default:
                    throw Fail(key.Start, $"Property '{keyScalar.Text}' is not a configuration property");
            }
        }

        return doc;
    }

    /// <summary>
    ///     Reads the value of a list key: null or a sequence of scalars.
    /// </summary>
    /// <param name="node">The value node. Must not be null.</param>
    /// <returns>The texts of the sequence, in document order; an empty array for null.</returns>
    /// <exception cref="InvalidDataException">Thrown when the value is not null or a sequence of scalars.</exception>
    private static string[] ReadList(Node node)
    {
        switch (node)
        {
            // A null value is an empty list
            case ScalarNode scalar when ConvertScalar(scalar) is null:
                return [];

            // A sequence holds the texts; a tag on the sequence is not supported
            case SequenceNode { Tag.Length: 0 } sequence:
                return [.. sequence.Children.Select(ReadItem)];

            default:
                throw Fail(node.Start, "A list must be a sequence");
        }
    }

    /// <summary>
    ///     Reads one entry of a list.
    /// </summary>
    /// <remarks>
    ///     An entry that is null stays null, as it always has: the list keeps the position of the entry.
    /// </remarks>
    /// <param name="node">The entry node. Must not be null.</param>
    /// <returns>The text of the entry.</returns>
    /// <exception cref="InvalidDataException">Thrown when the entry is not a scalar.</exception>
    private static string ReadItem(Node node)
    {
        switch (node)
        {
            case ScalarNode scalar:
                return ConvertScalar(scalar)!;

            // A mapping that carries the !!map tag is read as the text of a collection, as it always has been
            case MappingNode { Tag: MapTag }:
                return CollectionText;

            default:
                throw Fail(node.Start, "A list entry must be a scalar");
        }
    }

    /// <summary>
    ///     Gets the text that a scalar stands for.
    /// </summary>
    /// <remarks>
    ///     A plain scalar that is empty, <c>~</c>, <c>null</c>, <c>Null</c> or <c>NULL</c> is null whatever its
    ///     tag. Otherwise the text is the text as written; with the <c>!!int</c>, <c>!!float</c> or <c>!!bool</c>
    ///     tag the scalar is read as that type and its invariant text is returned, so <c>!!int 0x10</c> is
    ///     <c>16</c> and <c>!!bool yes</c> is <c>True</c>.
    /// </remarks>
    /// <param name="scalar">The scalar. Must not be null.</param>
    /// <returns>The text, or null for a null scalar.</returns>
    /// <exception cref="InvalidDataException">Thrown for a tag that is not supported or a text that does not match its tag.</exception>
    private static string? ConvertScalar(ScalarNode scalar)
    {
        // Only the tags of strings, numbers, booleans, timestamps and mappings are supported
        if (scalar.Tag.Length > 0 && scalar.Tag is not (StrTag or IntTag or FloatTag or BoolTag or TimestampTag or MapTag))
        {
            throw Fail(scalar.Start, $"The tag '{scalar.Tag}' is not supported");
        }

        // A plain null spelling is null
        if (scalar.Style == ScalarStyle.Plain && scalar.Text is "" or "~" or "null" or "Null" or "NULL")
        {
            return null;
        }

        try
        {
            return scalar.Tag switch
            {
                IntTag => ParseInteger(scalar.Text).ToString(CultureInfo.InvariantCulture),
                FloatTag => double.Parse(scalar.Text, YamlNumberFormat).ToString(CultureInfo.InvariantCulture),
                BoolTag => ParseBoolean(scalar.Text) ? bool.TrueString : bool.FalseString,
                TimestampTag => ParseTimestamp(scalar.Text),
                MapTag => throw new FormatException("A scalar cannot be read as a mapping"),
                _ => scalar.Text,
            };
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or IndexOutOfRangeException or ArgumentException)
        {
            throw Fail(scalar.Start, $"'{scalar.Text}' is not a valid value for the tag '{scalar.Tag}'");
        }
    }

    /// <summary>
    ///     Reads a YAML timestamp and gives the text that it has always had in a list: a date with no time of day
    ///     is <c>yyyy-MM-dd</c>, and any other timestamp is the invariant general date and time, converted to
    ///     local time when it has an offset.
    /// </summary>
    /// <param name="value">The text. Must not be null.</param>
    /// <returns>The text of the timestamp; empty for the earliest date.</returns>
    /// <exception cref="FormatException">Thrown when the text is not a date and time.</exception>
    private static string ParseTimestamp(string value)
    {
        var timestamp = DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (timestamp == DateTime.MinValue)
        {
            return string.Empty;
        }

        return timestamp.TimeOfDay == TimeSpan.Zero
            ? timestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : timestamp.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Reads a YAML boolean: <c>true</c>, <c>y</c>, <c>yes</c> or <c>on</c>, or <c>false</c>, <c>n</c>,
    ///     <c>no</c> or <c>off</c>, in any case.
    /// </summary>
    /// <param name="value">The text. Must not be null.</param>
    /// <returns>The boolean.</returns>
    /// <exception cref="FormatException">Thrown when the text is not a YAML boolean.</exception>
    private static bool ParseBoolean(string value)
    {
        // One trailing line feed is part of a block scalar and is not significant
        var text = value.EndsWith('\n') ? value[..^1] : value;
        if (text.Equals("true", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("y", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("on", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (text.Equals("false", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("n", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("no", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        throw new FormatException($"The value \"{value}\" is not a valid YAML Boolean");
    }

    /// <summary>
    ///     Reads a YAML integer of 32 bits: decimal, binary (<c>0b</c>), hexadecimal (<c>0x</c>), octal (a
    ///     leading <c>0</c>) or base 60 (<c>12:30</c>), with an optional sign and underscores between digits.
    /// </summary>
    /// <param name="value">The text. Must not be null.</param>
    /// <returns>The integer.</returns>
    /// <exception cref="FormatException">Thrown when the text is not a YAML integer.</exception>
    /// <exception cref="OverflowException">Thrown when the integer does not fit in 32 bits.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when the text is empty or holds only a sign.</exception>
    private static int ParseInteger(string value)
    {
        var index = 0;
        var isNegative = false;
        ulong result;

        // The sign
        if (value[0] == '-')
        {
            index++;
            isNegative = true;
        }
        else if (value[0] == '+')
        {
            index++;
        }

        if (value[index] == '0')
        {
            // Binary, octal, hexadecimal, or a decimal zero
            var numberBase = 10;
            if (index != value.Length - 1)
            {
                index++;
                if (value[index] == 'b')
                {
                    numberBase = 2;
                    index++;
                }
                else if (value[index] == 'x')
                {
                    numberBase = 16;
                    index++;
                }
                else
                {
                    numberBase = 8;
                }
            }

            // The digits, without underscores
            var digits = value[index..].Replace("_", string.Empty, StringComparison.Ordinal);
            result = numberBase switch
            {
                16 => ulong.Parse(digits, NumberStyles.HexNumber, YamlNumberFormat),
                10 => 0,
                _ => Convert.ToUInt64(digits, numberBase),
            };
        }
        else
        {
            // Decimal or base 60: the digits after the first colon are below 60
            result = 0;
            var chunks = value[index..].Split(':');
            for (var i = 0; i < chunks.Length; i++)
            {
                var chunk = ulong.Parse(chunks[i].Replace("_", string.Empty, StringComparison.Ordinal), CultureInfo.InvariantCulture);
                if (i > 0 && chunk >= 60)
                {
                    throw new FormatException($"Invalid base-60 digit: '{chunks[i]}'.");
                }

                result = checked((result * 60) + chunk);
            }
        }

        // The checked casts refuse an integer outside 32 bits
        return isNegative ? checked((int)-(long)result) : checked((int)result);
    }

    /// <summary>
    ///     Creates the failure that is reported at a position.
    /// </summary>
    /// <param name="mark">The position as SharpYaml counts it (from zero).</param>
    /// <param name="reason">What is wrong.</param>
    /// <returns>The exception to throw, with the one-based line and column of the position.</returns>
    private static InvalidDataException Fail(Mark mark, string reason) =>
        new($"{reason} (line {mark.Line + 1}, column {mark.Column + 1}).");

    /// <summary>
    ///     Reads the text as parsing events and returns the root node of its only document.
    /// </summary>
    /// <remarks>
    ///     The whole text is read: a syntax error anywhere in it, and a second document, are failures.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>The root node, or null when the text holds no document.</returns>
    /// <exception cref="YamlException">Thrown when the text is not valid YAML or is nested too deeply.</exception>
    /// <exception cref="InvalidDataException">Thrown for a second document or an alias of an unknown anchor.</exception>
    private static Node? ReadDocument(string yaml)
    {
        using var reader = new StringReader(yaml);
        var tree = new TreeReader(Parser.CreateParser(reader, MaxNestingDepth));
        return tree.Read();
    }

    /// <summary>
    ///     A node of the YAML tree: where it starts, as SharpYaml counts (from zero).
    /// </summary>
    /// <param name="start">The position where the node starts.</param>
    private abstract class Node(Mark start)
    {
        /// <summary>
        ///     Gets the position where the node starts.
        /// </summary>
        public Mark Start { get; } = start;
    }

    /// <summary>
    ///     A scalar node: the text as written, its style and its explicit tag.
    /// </summary>
    /// <param name="text">The text of the scalar; empty for a scalar with no text.</param>
    /// <param name="style">The style of the scalar.</param>
    /// <param name="tag">The explicit tag of the scalar; empty when it has none.</param>
    /// <param name="start">The position where the node starts.</param>
    private sealed class ScalarNode(string text, ScalarStyle style, string tag, Mark start) : Node(start)
    {
        /// <summary>
        ///     Gets the text of the scalar; empty for a scalar with no text.
        /// </summary>
        public string Text { get; } = text;

        /// <summary>
        ///     Gets the style of the scalar.
        /// </summary>
        public ScalarStyle Style { get; } = style;

        /// <summary>
        ///     Gets the explicit tag of the scalar; empty when it has none.
        /// </summary>
        public string Tag { get; } = tag;
    }

    /// <summary>
    ///     A sequence node: its entries and its explicit tag.
    /// </summary>
    /// <param name="tag">The explicit tag of the sequence; empty when it has none.</param>
    /// <param name="start">The position where the node starts.</param>
    private sealed class SequenceNode(string tag, Mark start) : Node(start)
    {
        /// <summary>
        ///     Gets the explicit tag of the sequence; empty when it has none.
        /// </summary>
        public string Tag { get; } = tag;

        /// <summary>
        ///     Gets the entries in document order.
        /// </summary>
        public List<Node> Children { get; } = [];
    }

    /// <summary>
    ///     A mapping node: its entries and its explicit tag.
    /// </summary>
    /// <param name="tag">The explicit tag of the mapping; empty when it has none.</param>
    /// <param name="start">The position where the node starts.</param>
    private sealed class MappingNode(string tag, Mark start) : Node(start)
    {
        /// <summary>
        ///     Gets the explicit tag of the mapping; empty when it has none.
        /// </summary>
        public string Tag { get; } = tag;

        /// <summary>
        ///     Gets the keys and values in document order, repeated keys included.
        /// </summary>
        public List<(Node Key, Node Value)> Entries { get; } = [];
    }

    /// <summary>
    ///     Builds the tree of the only document of a text from the parsing events.
    /// </summary>
    /// <remarks>
    ///     The parser is read forward one event at a time; the recursion is bounded by the nesting limit of the
    ///     parser. An alias becomes the node of its anchor, which is defined once the node is complete, so an
    ///     alias can never refer to a node that contains it, and an alias is never copied.
    /// </remarks>
    /// <param name="parser">The event parser, before its first event.</param>
    private sealed class TreeReader(IParser parser)
    {
        /// <summary>
        ///     The completed nodes that carry an anchor.
        /// </summary>
        private readonly Dictionary<string, Node> _anchors = new(StringComparer.Ordinal);

        /// <summary>
        ///     Reads the whole stream and returns the root of its document.
        /// </summary>
        /// <returns>The root node, or null when the text holds no document.</returns>
        /// <exception cref="YamlException">Thrown for a defect of the text.</exception>
        /// <exception cref="InvalidDataException">Thrown for a second document or an alias of an unknown anchor.</exception>
        public Node? Read()
        {
            // The stream start, then the document, or the end of an empty stream
            parser.MoveNext();
            parser.MoveNext();
            if (parser.Current is StreamEnd)
            {
                return null;
            }

            // The document: its root node and its end
            parser.MoveNext();
            var root = BuildNode();
            parser.MoveNext();

            // Only one document is allowed
            if (parser.Current is not StreamEnd)
            {
                throw Fail(parser.Current!.Start, "The configuration file must hold one YAML document");
            }

            return root;
        }

        /// <summary>
        ///     Builds the node that starts at the current event and leaves the parser after it.
        /// </summary>
        /// <returns>The node.</returns>
        /// <exception cref="InvalidDataException">Thrown for an alias of an unknown anchor.</exception>
        private Node BuildNode()
        {
            switch (parser.Current)
            {
                case Scalar scalar:
                    var scalarNode = new ScalarNode(scalar.Value ?? string.Empty, scalar.Style, scalar.Tag ?? string.Empty, scalar.Start);
                    parser.MoveNext();
                    return Register(scalar, scalarNode);

                case SequenceStart sequenceStart:
                    var sequenceNode = new SequenceNode(sequenceStart.Tag ?? string.Empty, sequenceStart.Start);
                    parser.MoveNext();
                    while (parser.Current is not SequenceEnd)
                    {
                        sequenceNode.Children.Add(BuildNode());
                    }

                    parser.MoveNext();
                    return Register(sequenceStart, sequenceNode);

                case MappingStart mappingStart:
                    var mappingNode = new MappingNode(mappingStart.Tag ?? string.Empty, mappingStart.Start);
                    parser.MoveNext();
                    while (parser.Current is not MappingEnd)
                    {
                        // An alias used as a key is refused, whatever it refers to
                        if (parser.Current is AnchorAlias keyAlias)
                        {
                            throw Fail(keyAlias.Start, "A key must be a scalar");
                        }

                        var key = BuildNode();
                        var value = BuildNode();
                        mappingNode.Entries.Add((key, value));
                    }

                    parser.MoveNext();
                    return Register(mappingStart, mappingNode);

                case AnchorAlias alias:
                    // An alias is not a NodeEvent, so it is handled on its own, as a key too
                    if (!_anchors.TryGetValue(alias.Value, out var target))
                    {
                        throw Fail(alias.Start, $"The alias '{alias.Value}' refers to an anchor that is not defined before it");
                    }

                    parser.MoveNext();
                    return target;

                default:
                    throw new InvalidDataException($"Unexpected YAML event {parser.Current?.GetType().Name}.");
            }
        }

        /// <summary>
        ///     Defines the anchor of a completed node, when the event carries one.
        /// </summary>
        /// <param name="nodeEvent">The event that started the node.</param>
        /// <param name="node">The completed node.</param>
        /// <returns>The node.</returns>
        private Node Register(NodeEvent nodeEvent, Node node)
        {
            if (!string.IsNullOrEmpty(nodeEvent.Anchor))
            {
                _anchors[nodeEvent.Anchor] = node;
            }

            return node;
        }
    }
}
