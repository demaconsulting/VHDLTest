package VHDLTest_PathHelpers {
    private import SoftwareItemMetadata::*;
    part def PathHelpers {
        doc /* Creates the missing folder of an output file and classifies file write failures. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DEMAConsulting.VHDLTest/Utilities/PathHelpers.cs");
            testFiles = ("test/DEMAConsulting.VHDLTest.Tests/Utilities/PathHelpersTests.cs");
            designFiles = ("docs/design/vhdltest/utilities/path-helpers.md");
            verificationFiles = ("docs/verification/vhdltest/utilities/path-helpers.md");
            requirementFiles = ("docs/reqstream/vhdltest/utilities/path-helpers.yaml");
        }
    }
}
