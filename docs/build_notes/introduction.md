# Introduction

This document contains the build notes for VHDLTest.

## Purpose

This document provides a record of the changes, new features, and bug fixes included
in this release of VHDLTest. It also records the versions of all tools used in
the build pipeline, providing traceability between the software artifacts and the
environment that produced them.

## Scope

This build notes report covers:

- Version information and commit details for this release
- Changes and new features implemented since the previous version
- Bugs fixed in this release
- Versions of all tools used in the build and compliance pipeline
- The software bill of materials (SBOM) of the package that a release publishes (the Linux build): the components it
  ships and the build-time tools recorded in it, grouped by license. The embedded CycloneDX and SPDX SBOMs conform to
  the NTIA 2021 minimum elements, and a release also attaches them as standalone files

## Behavior Changes

VHDLTest reads the configuration file as strict YAML 1.2 with the Core schema. The following input, which was
accepted before, is now an error that is reported with its line and column. No real configuration file known to DEMA
Consulting uses any of it.

- **A tag outside the Core schema** (YAML 1.2 section 10.3: the Core schema defines only `!!null`, `!!bool`, `!!int`,
  `!!float`, `!!str`, `!!seq`, and `!!map`), such as `!!timestamp` or `!custom`. `!!timestamp` used to give a date as
  text. It is refused with `Encountered an unresolved tag`.
- **A Core tag that does not match its value** (section 10.3.2: a tagged scalar must be a value of that tag's type),
  such as `!!int abc`, `!!bool yes` (a YAML 1.1 boolean), `!!int 1_000`, `!!int 12:30` (YAML 1.1 base 60), or
  `!!int 0b11`. It is refused with `The tag ... does not match the value`.
- **A tag that converts a value.** `!!int`, `!!float`, and `!!bool` used to convert the text (`!!int 0x10` gave `16`,
  `!!bool On` gave `True`); a tag now never converts, so `!!int 010` is the text `010` (section 10.3.2 reads a leading
  zero as decimal). A `!!str` on `null` or `~` is now the text, and `!!null` is the null (it was null whatever the tag).
- **A `!!map` entry in a list**, which used to give the text `(Collection)`, is now an entry that is not a scalar. A
  `!!seq` or `!!map` tag that matches its collection is accepted; a tag on a key is checked like any other tag.
- **A repeated key** (section 3.2.1: the keys of a mapping are unique), which used to keep the last value, is now
  refused with `Duplicate key` at the second occurrence.

A second document and a `<<` merge key were already refused, and still are.

## References

- [VHDLTest releases](https://github.com/demaconsulting/VHDLTest/releases)
