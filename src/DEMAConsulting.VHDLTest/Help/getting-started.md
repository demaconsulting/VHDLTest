---
title: Getting started
summary: Install the tool and a simulator, run test benches, and run them in CI.
aliases:
  - start
  - quickstart
  - examples
  - install
  - ci
  - github-actions
tags:
  - tutorial
order: 1
see-also:
  - command-line
  - configuration
  - simulators
  - test-results
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.VHDLTest
  - name: ci-steps
    kind: snippet
    language: yaml
    save-as: ci-steps.yaml
    description: GitHub Actions steps that set up .NET and GHDL and run the tests.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Install GHDL
        uses: ghdl/setup-ghdl@v1
        with:
          backend: mcode
      - name: Restore the local .NET tools
        run: dotnet tool restore
      - name: Run the VHDL test benches
        run: dotnet {{tool}} --config tests.yaml --simulator ghdl --results test-results.trx
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: validate
    kind: command
    language: shell
    description: Run the self-tests with the built-in mock simulator.
    content: '{{tool}} --validate --simulator mock'
    expect: 'Validation Passed'
  - name: first-run
    kind: command
    language: shell
    description: Run the sample tests.yaml with the mock simulator. Exits 1.
    content: '{{tool}} --config tests.yaml --simulator mock'
    exit: 1
    expect: 'Failed 2 of 4 tests'
  - name: real-run
    kind: snippet
    language: shell
    save-as: run-ghdl.sh
    description: Run the same tests with GHDL and save the results.
    content: |
      {{tool}} --config tests.yaml --simulator ghdl --results test-results.trx
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the list of options.
    content: '{{tool}} help command-line'
    expect: '--simulator'
---
{{tool}} runs VHDL test benches with a simulator and reports which passed. It
compiles the VHDL files that a configuration file lists, runs each test bench,
and exits 1 when a bench fails.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or
   later). A local tool runs as `dotnet {{tool}}`, as in the commands of these
   steps:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.VHDLTest
   ```

2. Install a simulator: GHDL, NVC, ModelSim, QuestaSim, Vivado, or Active-HDL.
   {{tool}} drives one that is installed; it does not include one (more in
   [[simulators]]).

3. Check it. The first command prints the version. The second runs the
   built-in self-tests with the mock simulator, which needs no installation
   (more in [[self-validation]]):

   ```shell
   dotnet {{tool}} --version
   dotnet {{tool}} --validate --simulator mock
   ```

4. Write a configuration file, tests.yaml, that lists the VHDL files and the
   test benches (full file: [[configuration#tests]]). Run it with the mock
   simulator first: two of the sample benches pass and two fail, so it exits 1.
   With a real simulator installed, run it with that simulator and save the
   results (more in [[test-results]]):

   ```shell
   dotnet {{tool}} --config tests.yaml --simulator mock
   dotnet {{tool}} --config tests.yaml --simulator ghdl --results test-results.trx
   ```

5. Run it in CI (GitHub Actions steps: [[#ci-steps]]). The steps set up .NET 10
   with actions/setup-dotnet, install GHDL, run `dotnet tool restore`, and then
   run `dotnet {{tool}}`. A failing bench exits 1 and fails the step. On Windows
   runners, GHDL needs MSYS2 set up first.

The other topics, and the version, validate, first-run, real-run, and topic
examples of this card, write commands in the global form `{{tool}} ...`; with a
local tool, start them with `dotnet {{tool}}`. Print any topic with
`dotnet {{tool}} help TOPIC`, find one with `dotnet {{tool}} help --search WORDS`,
and add --json to get any help answer as JSON ([[#topic]]).

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists,
and commit that file. For one machine, install the tool globally and run it as
{{tool}}, without the `dotnet` prefix:

```shell
dotnet tool install -g DemaConsulting.VHDLTest
```

## Files it writes

{{tool}} writes the files that options name, the simulator files in a
VHDLTest.out folder beside the configuration file, and, during --validate, a
validation.tmp folder that it removes afterwards. Some simulators also leave
files beside the configuration file (the list and the .gitignore entries to
add: [[configuration]]).

This help describes {{tool}} {{version}}.
