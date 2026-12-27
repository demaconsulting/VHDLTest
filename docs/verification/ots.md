# OTS Verification

## OTS Verification Strategy

VHDLTest verifies OTS software items through two complementary approaches:

1. **Integration tests** — For runtime OTS dependencies (YamlDotNet, DemaConsulting.TestResults,
   DemaConsulting.HelpCards), integration tests in the main test project exercise the actual OTS
   API through the VHDLTest unit under test. These tests prove that the required OTS features work
   correctly within the VHDLTest integration context.

2. **CI evidence** — OTS tools never ship and are verified by the evidence they produce in CI:
   their own self-validation results (`--validate --results`), FileAssert assertions on the
   artifacts they produce, or, for a test framework such as xUnit, the test run itself.
   Non-zero exit codes from any tool step also fail the pipeline.

## OTS Items

| Item | Type | Verification Approach |
| ---- | ---- | --------------------- |
| YamlDotNet | Runtime | Integration tests via ConfigDocument |
| DemaConsulting.TestResults | Runtime | Unit and integration tests via TestResults |
| DemaConsulting.HelpCards | Runtime | Unit and integration tests via HelpCommand |
| xUnit v3 | Build | Implicit — test suite execution |
| DemaConsulting.BuildMark | Build | CI pipeline execution and self-validation |
| DemaConsulting.VersionMark | Build | CI pipeline execution and self-validation |
| DemaConsulting.ReqStream | Build | CI pipeline execution and self-validation |
| DemaConsulting.SarifMark | Build | CI pipeline execution and self-validation |
| DemaConsulting.SonarMark | Build | CI pipeline execution and self-validation |
| DemaConsulting.ReviewMark | Build | CI pipeline execution and self-validation |
| DemaConsulting.PrintMark.Tool | Build | CI pipeline execution and FileAssert checks of the PDFs |
| DemaConsulting.SbomMark | Build | CI pipeline execution, self-validation, and FileAssert checks of the SBOMs |
| DemaConsulting.FileAssert | Build | CI pipeline execution |
| dotnet-sonarscanner | Build | CI pipeline execution and FileAssert report-task check |
| DemaConsulting.SysML2Tools | Build | CI pipeline execution and self-validation |
| DemaConsulting.CanvasNet.Tool | Build | CI pipeline execution and self-validation |
| DemaConsulting.YamlLint.Tool | Build | CI pipeline execution and self-validation |
| DemaConsulting.TextLint.Tool | Build | CI pipeline execution and self-validation |
| DemaConsulting.LintMark | Build | CI pipeline execution and self-validation |

Detailed verification evidence for each OTS item is in its own document under
`docs/verification/ots/` (runtime items) and `docs/verification/ots/tools/` (OTS tools).
