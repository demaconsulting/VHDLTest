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

using System.Text.RegularExpressions;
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
///         The rules are strict YAML 1.2 with the Core schema, and no input is relaxed or pre-processed: one
///         document; a mapping with the keys <c>files</c> and <c>tests</c> only, each given once; each value a
///         sequence of scalars, or null; a null spelling (<c>null</c>, <c>~</c>, an empty value) is null. Every
///         scalar is text, and is kept as written: a tag never converts it. A tag must be in the Core schema
///         (<c>!!null</c>, <c>!!bool</c>, <c>!!int</c>, <c>!!float</c>, <c>!!str</c>, <c>!!seq</c>,
///         <c>!!map</c>) and must fit the node that carries it (<c>!!int abc</c> and <c>!!bool yes</c> are
///         refused), and any other tag is refused. Failures are reported as exceptions with a one-based position,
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
    ///     The tag of a null, as the parser expands <c>!!null</c>.
    /// </summary>
    private const string NullTag = "tag:yaml.org,2002:null";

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
    ///     The tag of a sequence, as the parser expands <c>!!seq</c>.
    /// </summary>
    private const string SeqTag = "tag:yaml.org,2002:seq";

    /// <summary>
    ///     The tag of a mapping, as the parser expands <c>!!map</c>.
    /// </summary>
    private const string MapTag = "tag:yaml.org,2002:map";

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

        // Anything else than a mapping is refused
        if (root is not MappingNode mapping)
        {
            throw Fail(root.Start, "The configuration document must be a mapping");
        }

        var doc = new ConfigDocument();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (key, value) in mapping.Entries)
        {
            // A key must be a scalar; an alias or a collection used as a key is refused
            if (key is not ScalarNode keyScalar)
            {
                throw Fail(key.Start, "A key must be a scalar");
            }

            // A key may be given once, at the position of its second occurrence
            if (!seen.Add(keyScalar.Text))
            {
                throw Fail(key.Start, "Duplicate key");
            }

            // Only the two known keys are accepted (a merge key is an unknown key)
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

            // A sequence holds the texts
            case SequenceNode sequence:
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
    private static string ReadItem(Node node) =>
        node is ScalarNode scalar
            ? ConvertScalar(scalar)!
            : throw Fail(node.Start, "A list entry must be a scalar");

    /// <summary>
    ///     Gets the text that a scalar stands for.
    /// </summary>
    /// <remarks>
    ///     The text is always the text as written: a tag never converts it, so <c>!!int 10</c> is <c>10</c> and
    ///     <c>!!str true</c> is <c>true</c>. A plain scalar with no tag that is empty, <c>~</c>, <c>null</c>,
    ///     <c>Null</c> or <c>NULL</c>, and any scalar with the <c>!!null</c> tag (which fits only those texts), is
    ///     null. The tag has been checked already, by <see cref="CheckTag"/>.
    /// </remarks>
    /// <param name="scalar">The scalar. Must not be null.</param>
    /// <returns>The text, or null for a null scalar.</returns>
    private static string? ConvertScalar(ScalarNode scalar)
    {
        var isNull = scalar.Tag == NullTag ||
            (scalar.Tag.Length == 0 && scalar.Style == ScalarStyle.Plain && scalar.Text is "" or "~" or "null" or "Null" or "NULL");
        return isNull ? null : scalar.Text;
    }

    /// <summary>
    ///     Checks that the tag of a node is in the YAML Core schema and fits the node.
    /// </summary>
    /// <remarks>
    ///     A tag never converts a value: <c>!!int</c>, <c>!!bool</c>, <c>!!float</c>, and <c>!!null</c> are accepted
    ///     only on a scalar that the Core schema reads as that type (the text is kept as written, as for an
    ///     untagged scalar), <c>!!seq</c> only on a sequence, <c>!!map</c> only on a mapping, and <c>!!str</c> on
    ///     any scalar. Any other tag is refused. Stateless and thread-safe.
    /// </remarks>
    /// <param name="tag">The resolved tag. Must not be null or empty.</param>
    /// <param name="node">The node event that carries the tag. Must not be null.</param>
    /// <exception cref="InvalidDataException">Thrown when the tag is not allowed on the node.</exception>
    private static void CheckTag(string tag, NodeEvent node)
    {
        if (tag is not (StrTag or NullTag or BoolTag or IntTag or FloatTag or SeqTag or MapTag))
        {
            throw Fail(node.Start, $"Encountered an unresolved tag '{tag}'");
        }

        var fits = node switch
        {
            Scalar scalar => ScalarFitsTag(tag, scalar.Value ?? string.Empty),
            MappingStart => tag == MapTag,
            SequenceStart => tag == SeqTag,
            _ => true,
        };

        if (!fits)
        {
            throw Fail(node.Start, $"The tag '{tag}' does not match the value");
        }
    }

    /// <summary>
    ///     Tells whether the text of a scalar is a value of the type that a Core tag names.
    /// </summary>
    /// <remarks>
    ///     The patterns are those of the Core schema of YAML 1.2. A float may be written as an integer. Stateless
    ///     and thread-safe.
    /// </remarks>
    /// <param name="tag">The Core tag.</param>
    /// <param name="text">The text of the scalar.</param>
    /// <returns><see langword="true"/> when the tag fits the text.</returns>
    private static bool ScalarFitsTag(string tag, string text) =>
        tag switch
        {
            StrTag => true,
            NullTag => CoreNullRegex().IsMatch(text),
            BoolTag => CoreBoolRegex().IsMatch(text),
            IntTag => CoreIntRegex().IsMatch(text),
            FloatTag => CoreFloatRegex().IsMatch(text),
            _ => false,
        };

    /// <summary>
    ///     The Core schema text of a null.
    /// </summary>
    [GeneratedRegex(@"^(|~|null|Null|NULL)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreNullRegex();

    /// <summary>
    ///     The Core schema text of a boolean.
    /// </summary>
    [GeneratedRegex(@"^(true|True|TRUE|false|False|FALSE)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreBoolRegex();

    /// <summary>
    ///     The Core schema text of an integer: decimal, octal (<c>0o</c>), or hexadecimal (<c>0x</c>).
    /// </summary>
    [GeneratedRegex(@"^([-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreIntRegex();

    /// <summary>
    ///     The Core schema text of a float, including infinity and not-a-number.
    /// </summary>
    [GeneratedRegex(@"^([-+]?(\.[0-9]+|[0-9]+(\.[0-9]*)?)([eE][-+]?[0-9]+)?|[-+]?\.(inf|Inf|INF)|\.(nan|NaN|NAN))\z", RegexOptions.CultureInvariant)]
    private static partial Regex CoreFloatRegex();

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
    ///     A sequence node: its entries.
    /// </summary>
    /// <param name="start">The position where the node starts.</param>
    private sealed class SequenceNode(Mark start) : Node(start)
    {
        /// <summary>
        ///     Gets the entries in document order.
        /// </summary>
        public List<Node> Children { get; } = [];
    }

    /// <summary>
    ///     A mapping node: its entries.
    /// </summary>
    /// <param name="start">The position where the node starts.</param>
    private sealed class MappingNode(Mark start) : Node(start)
    {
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
                    CheckNodeTag(scalar);
                    var scalarNode = new ScalarNode(scalar.Value ?? string.Empty, scalar.Style, scalar.Tag ?? string.Empty, scalar.Start);
                    parser.MoveNext();
                    return Register(scalar, scalarNode);

                case SequenceStart sequenceStart:
                    CheckNodeTag(sequenceStart);
                    var sequenceNode = new SequenceNode(sequenceStart.Start);
                    parser.MoveNext();
                    while (parser.Current is not SequenceEnd)
                    {
                        sequenceNode.Children.Add(BuildNode());
                    }

                    parser.MoveNext();
                    return Register(sequenceStart, sequenceNode);

                case MappingStart mappingStart:
                    CheckNodeTag(mappingStart);
                    var mappingNode = new MappingNode(mappingStart.Start);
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
        ///     Checks the tag of a node event, when it has one.
        /// </summary>
        /// <param name="nodeEvent">The event that starts the node.</param>
        /// <exception cref="InvalidDataException">Thrown when the tag is not in the Core schema or does not fit.</exception>
        private static void CheckNodeTag(NodeEvent nodeEvent)
        {
            if (!string.IsNullOrEmpty(nodeEvent.Tag))
            {
                CheckTag(nodeEvent.Tag, nodeEvent);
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
