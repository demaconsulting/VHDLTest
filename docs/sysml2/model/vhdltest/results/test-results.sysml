package VHDLTest_TestResults {
    private import SoftwareItemMetadata::*;
    part def TestResults {
        doc /* A collection of test results. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DEMAConsulting.VHDLTest/Results/TestResults.cs");
            testFiles = ("test/DEMAConsulting.VHDLTest.Tests/Results/TestResultsTests.cs");
            designFiles = ("docs/design/vhdltest/results/test-results.md");
            verificationFiles = ("docs/verification/vhdltest/results/test-results.md");
            requirementFiles = ("docs/reqstream/vhdltest/results/test-results.yaml");
        }
    }

    // Writes the TRX and JUnit results files
    dependency TestResults to OtsDependencies::DemaConsultingTestResults;

    // Creates the folder of the results file before writing it
    dependency TestResults to VHDLTest_PathHelpers::PathHelpers;
}
