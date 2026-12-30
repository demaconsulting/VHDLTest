# OTS Software Design

This document describes the integration and usage design for each off-the-shelf (OTS) software
item used by VHDLTest. OTS items are third-party libraries and tools that VHDLTest depends on
but does not own or modify. The purpose of this document is to record the purpose, the features
exercised, and the integration pattern for each OTS item.

## OTS Strategy

VHDLTest follows a policy of minimal OTS dependency: only libraries that provide significant
functionality that would be complex and error-prone to implement in-house are included. Each
OTS dependency is referenced by a plain (minimum) version and reviewed for license compatibility. Runtime
dependencies are limited to those required at end-user execution time; build and analysis tools
are included only as `PrivateAssets` or as local .NET tools in `.config/dotnet-tools.json`.

## Runtime Dependencies

The following OTS libraries are deployed with VHDLTest as runtime dependencies. They are parts of the
system in `docs/sysml2/model/ots.sysml`, and each unit that uses one declares a dependency on it:

| Item | Purpose | Used by |
| --- | --- | --- |
| SharpYaml | YAML parsing of configuration files | `ConfigDocument` |
| DemaConsulting.TestResults | TRX and JUnit XML test results file generation | `TestResults` |
| DemaConsulting.HelpCards | Built-in help cards and the `help` command | `HelpCommand` |

Detailed integration design for each runtime dependency is in its own document under
`docs/design/ots/`.

## OTS Tools

The following OTS tools build, test, lint, and document VHDLTest and are not deployed with it. They
are parts of the `Toolchain` in `docs/sysml2/model/tools.sysml`:

![OTS Tools](ToolchainView.svg)

| Item | Purpose |
| ---- | ------- |
| xUnit | Unit test execution framework |
| dotnet-sonarscanner | Static analysis and SonarCloud publishing |
| DemaConsulting.ReqStream | Requirements traceability enforcement |
| DemaConsulting.BuildMark | Build notes generation |
| DemaConsulting.VersionMark | Tool version capture |
| DemaConsulting.ReviewMark | Formal review enforcement |
| DemaConsulting.PrintMark.Tool | Markdown to PDF document compilation |
| DemaConsulting.SbomMark | Package SBOM generation, verification, and reporting |
| DemaConsulting.CanvasNet.Tool | README hero image rendering and comparison |
| DemaConsulting.FileAssert | Document and artifact assertions in CI |
| DemaConsulting.SarifMark | SARIF report processing |
| DemaConsulting.SonarMark | SonarCloud quality gate check |
| DemaConsulting.SysML2Tools | Architecture model validation and diagram rendering |
| DemaConsulting.YamlLint.Tool | YAML lint and auto-fix |
| DemaConsulting.TextLint.Tool | Spell checking |
| DemaConsulting.LintMark | Markdown lint and auto-fix |

Detailed integration design for each OTS tool is in its own document under
`docs/design/ots/tools/`.
