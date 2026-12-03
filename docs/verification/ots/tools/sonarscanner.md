## dotnet-sonarscanner Verification

### Verification Approach

dotnet-sonarscanner has no self-validation mode. The `build` job in `.github/workflows/build.yaml`
invokes dotnet-sonarscanner to wrap the `dotnet build` and `dotnet test` steps and publish analysis
results to SonarCloud. After the `end` step, FileAssert runs the `sonarscanner` tests of
`.fileassert.yaml` and writes `artifacts/fileassert-sonarscanner-{os}.trx`, which checks that the
scanner wrote its `report-task.txt` file with the identifier (`ceTaskId=`) SonarCloud assigned to
the submitted analysis.

### Test Environment

CI/CD pipeline environment — GitHub Actions runner on Ubuntu, Windows, and macOS (build
job matrix). A valid `SONAR_TOKEN` must be available as a secret, and the SonarCloud
project `demaconsulting_VHDLTest` must be configured to accept analysis submissions.

### Acceptance Criteria

The dotnet-sonarscanner `begin` and `end` steps in the CI build job complete with exit
code 0 on all platform combinations in the matrix, and `SonarScanner_AnalysisSubmitted`
passes on each of them.

### Test Scenarios

- **Analysis begin**: `dotnet dotnet-sonarscanner begin /k:"demaconsulting_VHDLTest" ...`
  configures the analysis context. A zero exit code confirms that dotnet-sonarscanner
  accepted all configuration parameters and initialized the analysis session.
- **Analysis end and publication**: `dotnet dotnet-sonarscanner end /d:sonar.token=...`
  finalizes analysis and publishes results to SonarCloud.
- **SonarScanner_AnalysisSubmitted**: FileAssert checks that exactly one
  `.sonarqube/**/report-task.txt` file exists and contains `ceTaskId=`, confirming that
  SonarCloud accepted the submitted analysis task.
