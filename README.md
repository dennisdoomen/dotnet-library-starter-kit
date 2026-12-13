<h1 align="center">
  <br>
  .NET Library Starter Kit
  <br>
</h1>

<h4 align="center">
A battle-tested starter kit for building open-source and internal NuGet libraries, born from half a billion downloads.
</h4>

<div align="center">

[![](https://img.shields.io/github/actions/workflow/status/dennisdoomen/dotnet-package-templates/build.yml?branch=main)](https://github.com/dennisdoomen/dotnet-package-templates/actions?query=branch%3amain)
[![](https://img.shields.io/github/release/dennisdoomen/dotnet-package-templates.svg?label=latest%20release&color=007edf)](https://github.com/dennisdoomen/dotnet-package-templates/releases/latest)
[![](https://img.shields.io/nuget/dt/DotNetLibraryPackageTemplates.svg?label=downloads&color=007edf&logo=nuget)](https://www.nuget.org/packages/DotNetLibraryPackageTemplates)
![GitHub Repo stars](https://img.shields.io/github/stars/dennisdoomen/dotnet-package-templates?style=flat)
[![GitHub contributors](https://img.shields.io/github/contributors/dennisdoomen/dotnet-package-templates)](https://github.com/dennisdoomen/dotnet-package-templates/graphs/contributors)
[![GitHub last commit](https://img.shields.io/github/last-commit/dennisdoomen/dotnet-package-templates)](https://github.com/dennisdoomen/dotnet-package-templates)
[![GitHub commit activity](https://img.shields.io/github/commit-activity/m/dennisdoomen/dotnet-package-templates)](https://github.com/dennisdoomen/dotnet-package-templates/graphs/commit-activity)
[![open issues](https://img.shields.io/github/issues/dennisdoomen/dotnet-package-templates)](https://github.com/dennisdoomen/dotnet-package-templates/issues)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg?style=flat-square)](https://makeapullrequest.com)

<a href="#about">About</a> •
<a href="#download">Download</a> •
<a href="#how-do-i-use-it">How To Use</a> •
<a href="#building">Building</a> •
<a href="#contributors">Contributors</a> •
<a href="#versioning">Versioning</a> •
<a href="#credits">Credits</a> •
<a href="#you-may-also-like">Related</a> •
<a href="#license">License</a>

</div>

## About

### What's this?

A bunch of `dotnet new` templates to quickly get you started building high-quality binary or source-only open-source and non-open-source libraries including everything you need to publish it on NuGet or make it available as open-source.

It includes:
* Multi-targeting to cover as many .NET frameworks as possible
* Separate templates for internal (or "inner sourced") as well as open-source libraries
* Support for both GitHub and Azure DevOps Repositories/Pipelines
* Can create projects for binary or source-only packages
* Code coverage using [Coverlet](https://github.com/coverlet-coverage/coverlet) and [octocov](https://github.com/k1LoW/octocov)
* Optional static analysis and quality gates through [SonarCloud](https://sonarcloud.io) (just add a `SONAR_TOKEN` secret to opt in)
* Static code analysis using Roslyn analyzers [StyleCopAnalyzers](https://github.com/DotNetAnalyzers/StyleCopAnalyzers), [Roslynator](https://github.com/dotnet/roslynator), [CSharpGuidelinesAnalyzer](https://github.com/bkoelman/CSharpGuidelinesAnalyzer) and [Meziantou](https://github.com/meziantou/Meziantou.Framework).
* Auto-formatting using (a slightly opinionated) `.editorconfig` and settings honored by [JetBrains Rider](https://www.jetbrains.com/rider/) and [ReSharper](https://www.jetbrains.com/resharper/)
* A [Fallout](https://fallout.build/) C# build script that you can run locally as well as in your CI/CD pipeline
* A GitHub Actions workflow that builds, tests, packages and publishes your library
* Dependency updates using Dependabot or, optionally, [Renovate](https://docs.renovatebot.com/)
* A CodeQL workflow (GitHub templates only) that scans for security vulnerabilities on pull requests, pushes to `main` and a weekly schedule
* GitHub issue templates to streamline bug reporting and feature requests
* An extensive read-me
* Automatic versioning using [GitVersion](https://gitversion.net/) and tagging
* Contribution guidelines
* Customized release notes templates for GitHub connected to pull requests labels.
* A test project using [xUnit](https://xunit.net/) and [Fluent Assertions 7](https://fluentassertions.com/)
* Validation of the public API of the library against snapshots using [PublicApiGenerator](https://github.com/PublicApiGenerator/PublicApiGenerator) and [DiffPlex](https://github.com/mmanela/diffplex)
* Optional mutation testing using [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/), through the `RunMutationTests` build target
* NuGet auditing using .NET built-in auditing capabilities
* Instructions for AI coding agents in an `AGENTS.md` file, plus the [C# coding guidelines](https://csharpcodingguidelines.com/) and the [agent skills](https://github.com/dennisdoomen/skills) for code review, commits and pull requests under `.agents/skills`
* An example `SKILL.md` that is packed with the NuGet package and copied to `.agents/skills` of every project that uses it, so AI coding agents learn how to use your library
* An optional benchmark project using [BenchmarkDotNet](https://benchmarkdotnet.org/)
* NuGet package and licensing scanning through [PackageGuard](https://github.com/dennisdoomen/packageguard?tab=readme-ov-file#readme), including a package risk report uploaded to GitHub code scanning and a CycloneDX Software Bill of Materials (SBOM) attested alongside the NuGet package

### What's so special about that?

I like to build my software systems in a nicely broken down set of libraries that are easy to maintain, test and deploy based on the [Principles Of Successful Package Management](https://www.dennisdoomen.com/2016/10/principles-for-successful-package.html). However, every time I or the teams I work with need to start a new library or reusable component, we have to piece together so much from other projects that I felt this would fill the gap.

This is the result of years of experience in building in-house and open-source libraries that are used by thousands of developers around the world. I hope it's a great starting point for building your own libraries.

**Tip** You can also use this as a starting point for a [GitHub Template Repository](https://docs.github.com/en/repositories/creating-and-managing-repositories/creating-a-template-repository), fork and adapt the repository for your own company, or use it as an organization template in Azure DevOps.

### Who created this?
My name is Dennis Doomen and I'm a Microsoft MVP and Principal Consultant at [Aviva Solutions](https://avivasolutions.nl/) with three decades of experience under my belt. As a coding architect, I specialize in designing full-stack enterprise solutions based on .NET as well as providing coaching on all aspects of designing, building, deploying and maintaining software systems. I'm the author of several open-source projects such as [Fluent Assertions](https://www.fluentassertions.com), [Mockly](https://github.com/dennisdoomen/mockly), [Reflectify](https://github.com/dennisdoomen/reflectify), [Liquid Projections](https://www.liquidprojections.net), and I've been maintaining [coding guidelines for C#](https://www.csharpcodingguidelines.com) since 2001.

Contact me through [Email](mailto:dennis.doomen@avivasolutions.nl), [Bluesky](https://bsky.app/profile/dennisdoomen.com), [Twitter/X](https://twitter.com/ddoomen) or [Mastadon](https://mastodon.social/@ddoomen)

## Download

This repository is available as [a NuGet package](https://www.nuget.org/packages/DotNetLibraryPackageTemplates) on https://nuget.org. To install it, use the following command-line:

```
dotnet new install DotNetLibraryPackageTemplates
```

You can update the templates using the following command.

```
dotnet new update
```

## How do I use it?

### Generating the library skeleton

1. Create a new directory for your library initialized with Git
1. Run the following command to start building an internal library for GitHub

   ```
   dotnet new nooss-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary
   ```

    Or, if you prefer to build a NuGet package that only adds source files to a project (and avoids binary dependencies)

    ```
   dotnet new nooss-source-only-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary
    ```

    Or, if you want to build an open-source packages, use either of the following

    ```
   dotnet new oss-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary
    ```

    ```
   dotnet new oss-source-only-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary
    ```

    If you are still using Azure DevOps, we got you covered, but you need the organization and project names as well. Again, choose between a binary package or a source-only package.

    ```
   dotnet new azdo-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary --organization MyDevOpsOrganization --projectName MyDevOpsProject
    ```

    ```
   dotnet new azdo-source-only-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary --organization MyDevOpsOrganization --projectName MyDevOpsProject
    ```

    The GitHub templates use [Dependabot](https://docs.github.com/en/code-security/dependabot) to keep the NuGet packages and GitHub Actions up-to-date. If you prefer [Renovate](https://docs.renovatebot.com/), add `--dependency-updater renovate`. You get a `.github/renovate.json` instead of `.github/dependabot.yml`, so you don't get duplicate pull requests. It groups related updates (such as all analyzers or all xUnit packages) into one pull request, updates the .NET SDK in `global.json`, and automatically merges patch updates of analyzers, test and build packages.

    ```
   dotnet new oss-nuget-class-library-sln --name TheNameOfYourAwesomeLibrary --dependency-updater renovate
    ```

    Renovate only works after you install the [Renovate GitHub App](https://github.com/apps/renovate) on your repository or organization. That is why Dependabot is the default. The Azure DevOps templates do not have this option.

1. Optionally, add `--benchmarks true` to any of these commands to include a [BenchmarkDotNet](https://benchmarkdotnet.org/) project with an example benchmark. You can run the benchmarks using `build.ps1 RunBenchmarks`. This target is never part of the normal build, because benchmarks are slow and their results are not reliable on shared CI agents.
1. Optionally, run `build.ps1 RunMutationTests` to find out which code changes your tests fail to catch, using [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/). This target is never part of the normal build, because mutation testing is slow. It only mutates the `net10.0` build to keep the run time down, and uses lenient thresholds in `stryker-config.json` that you can tighten over time.
1. Make the necessary changes to the generated code (see next section)
1. Commit the changes to your repository into a new commit. Without it, the build script will crash on generating the version number.
1. Run `build.ps1` to build the code, run the tests, and package the library into a NuGet package in the `Artifacts` directory.

### What to do after that

The generated solution contains a read-me that provides additional tips to get started. 

### Adopting the starter kit in an existing library

Already have a library with users? You don't have to start again. The [adoption guide](https://github.com/dennisdoomen/dotnet-library-starter-kit/blob/main/ADOPTING.md) explains how to add the build script, analyzers, API verification and pipelines to an existing repository. It includes a script that does most of the work for you.

## Additional things to be aware of

### About NuGet auditing
By default, a `dotnet restore` will also check the NuGet packages [for any vulnerabilities](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages). If you run into those, there are a couple of options you can take.
1. Update the dependencies to a version that resolve the vulnerability
1. Update the `WarningsNotAsErrors` element in the `Directory.Build.Props` file to include the relevant `NU190x` error codes as listed [here](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages#warning-codes).
1. Disable auditing entirely by setting the `NuGetAudit` element to `false` in that same `Directory.Build.Props` file.

### About API verification

The `ApiVerificationTests` will generate a `.txt` file containing a representation (per target framework) of the public API of your library. It's a nice technique to prevent accidentally introducing breaking changes. So, whenever the structure of your API changes compared to the snapshot stored in the `ApprovedApi` folder, the test will fail. You can then use `AcceptApiChanges.ps1` to update the snapshots and make the test succeed again.

## Building

To build this repository locally, you need the following:
* The [.NET SDK](https://dotnet.microsoft.com/en-us/download/visual-studio-sdks) for .NET 10.0 (see `global.json`).
* Visual Studio, JetBrains Rider or Visual Studio Code with the C# DevKit

You can also build, run the unit tests and package the code using the following command-line:

`build.ps1`

Or, if you have, the [Fallout tool installed](https://fallout.build/):

`fallout`

Also try using `--help` to see all the available options or `--plan` to see what the scripts does.

## Contributors

Your contributions are always welcome! Please have a look at the [contribution guidelines](CONTRIBUTING.md) first.

<a href="https://github.com/dennisdoomen/dotnet-package-templates/graphs/contributors">
  <img src="https://contrib.rocks/image?repo=dennisdoomen/dotnet-package-templates" alt="contrib.rocks image" />
</a>

(Made with [contrib.rocks](https://contrib.rocks))

## Versioning
This library uses [Semantic Versioning](https://semver.org/) to give meaning to the version numbers. For the versions available, see the [tags](/releases) on this repository.

## Credits
This library wouldn't have been possible without the following tools, packages and companies:

* [ASP.NET Core Template](https://github.com/NikolayIT/ASP.NET-Core-Template) - Created by [Nikolay Kostov](https://github.com/NikolayIT) and the inspiration for this repo.
* [Scriban](https://github.com/scriban/scriban/) - A fast, powerful, safe and lightweight scripting language and engine by [Alexandre Mutel](https://github.com/xoofx)
* [Fallout](https://fallout.build/) - Smart automation for DevOps teams and CI/CD pipelines by [Matthias Koch](https://github.com/matkoch)
* [Rider](https://www.jetbrains.com/rider/) - The world's most loved .NET and game dev IDE by [JetBrains](https://www.jetbrains.com/)
* [xUnit](https://xunit.net/) - Community-focused unit testing tool for .NET by [Brad Wilson](https://github.com/bradwilson)
* [Coverlet](https://github.com/coverlet-coverage/coverlet) - Cross platform code coverage for .NET by [Toni Solarin-Sodara](https://github.com/tonerdo)
* [Polysharp](https://github.com/Sergio0694/PolySharp) - Generated, source-only polyfills for C# language features by [Sergio Pedri](https://github.com/Sergio0694)
* [GitVersion](https://gitversion.net/) - From git log to SemVer in no time
* [ReportGenerator](https://reportgenerator.io/) - Converts coverage reports by [Daniel Palme](https://github.com/danielpalme)
* [StyleCopyAnalyzer](https://github.com/DotNetAnalyzers/StyleCopAnalyzers) - StyleCop rules for .NET
* [Roslynator](https://github.com/dotnet/roslynator) - A set of code analysis tools for C# by [Josef Pihrt](https://github.com/josefpihrt)
* [CSharpCodingGuidelines](https://github.com/bkoelman/CSharpGuidelinesAnalyzer) - Roslyn analyzers by [Bart Koelman](https://github.com/bkoelman) to go with the [C# Coding Guidelines](https://csharpcodingguidelines.com/)
* [Meziantou](https://github.com/meziantou/Meziantou.Framework) - Another set of awesome Roslyn analyzers by [Gérald Barré](https://github.com/meziantou)
* [DiffPlex](https://github.com/mmanela/diffplex) - Text diffing by [Matthew Manela](https://github.com/mmanela)

## Support the project
* [Github Sponsors](https://github.com/sponsors/dennisdoomen)
* [Tip Me](https://paypal.me/fluentassertions)
* [Buy me a Coffee](https://ko-fi.com/dennisdoomen)
* [Sponsor Me](https://www.patreon.com/bePatron?u=9250052&redirect_uri=http%3A%2F%2Ffluentassertions.com%2F&utm_medium=widget)

## You may also like

* [My Blog](https://www.dennisdoomen.com)
* [FluentAssertions](https://github.com/fluentassertions/fluentassertions) - Extension methods to fluently assert the outcome of .NET tests
* [Mockly](https://github.com/dennisdoomen/mockly) - Fluent HTTP mocking for .NET like it should have been done
* [PackageGuard](https://github.com/dennisdoomen/packageguard?tab=readme-ov-file#readme) - Get a grip on your open-source packages
* [Reflectify](https://github.com/dennisdoomen/reflectify?tab=readme-ov-file#readme) - Reflection extensions without causing dependency pains
* [Pathy](https://github.com/dennisdoomen/pathy?tab=readme-ov-file#readme) - Fluently building and using file and directory paths without binary dependencies
* [C# Coding Guidelines](https://csharpcodingguidelines.com/) - Forkable coding guidelines for all C# versions

## License
This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.
