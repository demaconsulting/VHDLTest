package VHDLTest_UtilitiesSubsystem {
    public import VHDLTest_PathHelpers::*;
    private import SoftwareItemMetadata::*;
    part def UtilitiesSubsystem {
        doc /* Shared helper functions used by the other subsystems. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DEMAConsulting.VHDLTest.Tests/Utilities/UtilitiesSubsystemTests.cs");
            designFiles = ("docs/design/vhdltest/utilities.md");
            verificationFiles = ("docs/verification/vhdltest/utilities.md");
            requirementFiles = ("docs/reqstream/vhdltest/utilities/utilities.yaml");
        }

        part pathHelpers : PathHelpers;
    }
}
