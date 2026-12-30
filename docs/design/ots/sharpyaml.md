## SharpYaml Integration Design

### Purpose

SharpYaml is a YAML parser for .NET. VHDLTest uses it to read the YAML test configuration file into a
`ConfigDocument` instance, which is then validated and promoted to an `Options` record for use by the rest of the
application. It is chosen because it exposes parsing events in which every node and every syntax error carries a line
and column, because the events do not rely on reflection, and because it lets the reader bound what it reads with a
nesting limit. It is faster and uses less memory than the library it replaced, which has no limit on nesting (a deeply
nested file overflows the stack, which ends the process and cannot be caught). It is a runtime dependency that ships
with the tool.

### Features Used

- `Parser.CreateParser(TextReader, int)` to read the whole text as parsing events (`DocumentStart`, `MappingStart`,
  `SequenceStart`, `Scalar`, `AnchorAlias`, and their ends), with the nesting limit of 64 levels stated explicitly
- The `Scalar` event for the text, style, and tag of a scalar, and the `MappingStart` and `SequenceStart` events for
  the tag of a collection; every tag is checked against the YAML Core schema and its node
- The `Start` `Mark` (zero-based line and column) of each event, for the one-based position that a refused document
  reports
- `YamlException` to report a syntax error or a document that is nested too deeply

Deliberately not used: the typed deserializer and the node tree loader (`YamlSerializer`, `YamlStream.Load`), which
would make the reader reflection-dependent, expand aliases, and hide node positions; and the overloads that take a
`Stream`, which decode strictly and throw for a byte that is not UTF-8.

### Integration Pattern

SharpYaml is consumed as a plain-version package reference of the tool. `ConfigDocument` is the only unit that uses it,
in its `ConfigDocument.Yaml.cs` part; no SharpYaml type appears in a public signature. No state is shared between
reads and nothing needs disposal or initialization.

`ConfigDocument.ReadFile` reads the configuration file into a string via `File.ReadAllText` and gives the text to a
private reader that builds a small tree of scalar, sequence, and mapping nodes from the parsing events. The reader
then checks the tree and fills the `Files` and `Tests` arrays. If the YAML is malformed, is nested too deeply, or is
not a configuration document, any exception is caught and re-thrown as an `InvalidOperationException`, ensuring a
consistent exception type for callers.

```csharp
ConfigDocument? doc;
try
{
    doc = ParseYaml(content);
}
catch (Exception ex)
{
    throw new InvalidOperationException($"Configuration document {filename} is invalid", ex);
}
```

1. The text is given to SharpYaml as a string, so no byte of the file is decoded by SharpYaml. The nesting limit is 64
   levels, stated explicitly, because it is the only protection between a hostile file and a stack overflow.
2. An alias becomes the node of its anchor, which is defined once the node is complete, so an alias is never expanded
   and cannot refer to a node that contains it. An alias is not a `NodeEvent` in SharpYaml, so it is handled
   explicitly, and an alias used as a mapping key is refused.
3. Exactly one document is accepted: the event after the first document must be the end of the stream, so a second
   document, even an empty one, is refused, and a syntax error anywhere in the text fails the read.
4. A `YamlException` from the parser is kept as the inner exception of the `InvalidOperationException`. A document
   that is valid YAML but not a configuration document is refused with an `InvalidDataException` that carries the
   reason and the one-based line and column, which are the zero-based `Mark` plus one.
5. A merge key (`<<`) is an ordinary key, so it is refused as an unknown key; it is never expanded. A key written
   twice is refused at its second occurrence.
6. A tag is checked as its node is read: a tag outside the Core schema is refused as unresolved, and a Core tag must
   fit its node (`!!int abc` and `!!bool yes` are refused), so a tag never converts a value and the text of a scalar
   is always kept as written.

The package version is a plain (minimum) version. The behavior that the reader relies on (the limit, the character set,
the indentation rules of flow collections, the reasons and positions of errors) can change between releases, so it is
proved by the `ConfigDocument` and `Options` tests, not by a version check: an update that changes it fails those
tests, and is then handled in that change by fixing the reader or the tests, reviewing the license of the package in
the package SBOM, and updating this design, the OTS requirements, and the verification evidence.
