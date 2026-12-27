package OtsDependencies {
    private import SoftwareItemMetadata::*;
    doc /* Off-the-shelf (OTS) dependencies used by VHDLTest. */

    part def SharpYaml {
        doc /* OTS: SharpYaml. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/sharpyaml.md");
            verificationFiles = ("docs/verification/ots/sharpyaml.md");
            requirementFiles = ("docs/reqstream/ots/sharpyaml.yaml");
        }
    }

    part def DemaConsultingTestResults {
        doc /* OTS: DemaConsulting.TestResults. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/demaconsulting-testresults.md");
            verificationFiles = ("docs/verification/ots/demaconsulting-testresults.md");
            requirementFiles = ("docs/reqstream/ots/demaconsulting-testresults.yaml");
        }
    }

    part def HelpCards {
        doc /* OTS: DemaConsulting.HelpCards. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
        }
    }
}
