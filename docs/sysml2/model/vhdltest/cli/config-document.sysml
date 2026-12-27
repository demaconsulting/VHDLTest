package VHDLTest_ConfigDocument {
    private import SoftwareItemMetadata::*;
    part def ConfigDocument {
        doc /* YAML configuration document parser. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DEMAConsulting.VHDLTest/Cli/ConfigDocument.cs", "src/DEMAConsulting.VHDLTest/Cli/ConfigDocument.Yaml.cs");
            testFiles = ("test/DEMAConsulting.VHDLTest.Tests/Cli/ConfigDocumentTests.cs");
            designFiles = ("docs/design/vhdltest/cli/config-document.md");
            verificationFiles = ("docs/verification/vhdltest/cli/config-document.md");
            requirementFiles = ("docs/reqstream/vhdltest/cli/config-document.yaml");
        }
    }

    // Reads the YAML configuration file
    dependency ConfigDocument to OtsDependencies::SharpYaml;
}
