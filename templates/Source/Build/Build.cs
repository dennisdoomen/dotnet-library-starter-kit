using System;
using System.Linq;
using System.Xml.Linq;
using Fallout.Common;
{{~ if azdo ~}}
using Fallout.Common.CI.AzurePipelines;
{{~ else ~}}
using Fallout.Common.CI.GitHubActions;
{{~ end ~}}
using Fallout.Common.IO;
using Fallout.Solutions;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.Coverlet;
using Fallout.Common.Tools.DotNet;
using Fallout.Common.Tools.GitVersion;
using Fallout.Common.Tools.ReportGenerator;
{{~ if !azdo ~}}
using Fallout.Common.Tools.SonarScanner;
{{~ end ~}}
using Fallout.Common.Utilities;
using Fallout.Common.Utilities.Collections;
using static Fallout.Common.Tools.DotNet.DotNetTasks;
using static Fallout.Common.Tools.ReportGenerator.ReportGeneratorTasks;
{{~ if !azdo ~}}
using static Fallout.Common.Tools.SonarScanner.SonarScannerTasks;
{{~ end ~}}
using static Serilog.Log;

class Build : FalloutBuild
{
    public static int Main() => Execute<Build>(x => x.Default);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

{{~ if azdo ~}}
    [Parameter("The Git specification of the branch or PR that is being build (e.g. ref/pull/123/merge or refs/heads/main)")]
    string BranchSpec = "";

    [Parameter("A unique number for the build, e.g. 1234")]
    string BuildNumber = "";

    [Parameter(
        "Set the URI of the NuGet artifacts API, which is used to publish packages generated during the build process.")]
    readonly string NugetArtifactsApiUri =
        "https://pkgs.dev.azure.com/MyOrganization/MyProject/_packaging/MyFeed/nuget/v3/index.json";
{{~ else ~}}
    GitHubActions GitHubActions => GitHubActions.Instance;

    string BranchSpec => GitHubActions?.Ref;

    string BuildNumber => GitHubActions?.RunNumber.ToString();

    [Parameter(
        "Set the URI specifying the location of the NuGet artifacts API, which is used to publish packages generated during the build process.")]
    readonly string NugetArtifactsApiUri = "https://api.nuget.org/v3/index.json";
{{~ end ~}}

    [Parameter("The API key used to push to the NuGet artifacts API. For nuget.org in CI, this is the short-lived key from NuGet Trusted Publishing (NuGet/login), not a stored secret.")]
    [Secret]
    readonly string NugetArtifactsApiKey;

    [Parameter("The key to use for scanning packages on GitHub")]
    [Secret]
    readonly string GitHubApiKey;

{{~ if !azdo ~}}
    [Parameter("The token used to authenticate with SonarCloud. Leave empty to skip SonarCloud analysis entirely.")]
    [Secret]
    readonly string SonarToken;

    // Defaults to the GitHub repository owner and "owner_repo", so no extra
    // dotnet-new parameters are required to opt in to SonarCloud analysis.
    string SonarOrganization => GitHubActions?.RepositoryOwner;

    string SonarProjectKey => GitHubActions?.Repository.Replace('/', '_');

    [Parameter("The URL of the SonarQube/SonarCloud server to analyze against.")]
    readonly string SonarHostUrl = "https://sonarcloud.io";

    bool UseSonarCloud => !string.IsNullOrWhiteSpace(SonarToken);
{{~ end ~}}

    [Solution(GenerateProjects = true)]
    readonly Solution Solution;

    [GitVersion(Framework = "net10.0", NoFetch = true, NoCache = true)]
    readonly GitVersion GitVersion;

    AbsolutePath ArtifactsDirectory => RootDirectory / "Artifacts";

    AbsolutePath TestResultsDirectory => RootDirectory / "TestResults";

    AbsolutePath CoverageResultsFile => TestResultsDirectory / "Cobertura.xml";

    [NuGetPackage("PackageGuard", "PackageGuard.dll")]
    Tool PackageGuard;

    [NuGetPackage("JetBrains.ReSharper.GlobalTools", "inspectcode.exe")]
    Tool InspectCode;

    // The .exe only runs on Windows. The package ships a shell script as the cross-platform entry point.
    [NuGetPackage("JetBrains.ReSharper.GlobalTools", "inspectcode.sh")]
    Tool InspectCodeUnix;

    string SemVer;

    Target CalculateNugetVersion => _ => _
        .Executes(() =>
        {
            SemVer = GitVersion.SemVer;
            if (IsPullRequest)
            {
                Information(
                    "Branch spec {branchspec} is a pull request. Adding build number {buildnumber}",
                    BranchSpec, BuildNumber);

                SemVer = string.Join('.', GitVersion.SemVer.Split('.').Take(3).Union(new[]
                {
                    BuildNumber
                }));
            }

            Information("SemVer = {semver}", SemVer);
        });

    Target Restore => _ => _
        .Executes(() =>
        {
            DotNetRestore(s => s
                .SetProjectFile(Solution)
                .EnableNoCache());
        });

{{~ if !azdo ~}}
    Target SonarBegin => _ => _
        .DependsOn(Restore)
        .OnlyWhenDynamic(() => UseSonarCloud)
        .Executes(() =>
        {
            Information("Starting SonarCloud analysis for project {ProjectKey}", SonarProjectKey);

            SonarScannerBegin(s => s
                .SetProjectKey(SonarProjectKey)
                .SetOrganization(SonarOrganization)
                .SetServer(SonarHostUrl)
                .SetToken(SonarToken)
                .SetVersion(GitVersion.SemVer)
                .SetGenericCoveragePaths(TestResultsDirectory / "reports" / "SonarQube.xml"));
        });
{{~ end ~}}

    Target Compile => _ => _
        .DependsOn(CalculateNugetVersion)
        .DependsOn(Restore)
{{~ if !azdo ~}}
        .DependsOn(SonarBegin)
{{~ end ~}}
        .Executes(() =>
        {
            ReportSummary(s => s
                .WhenNotNull(SemVer, (summary, semVer) => summary
                    .AddPair("Version", semVer)));

            DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .EnableNoLogo()
                .EnableNoRestore()
				.SetVersion(SemVer)
                .SetAssemblyVersion(GitVersion.AssemblySemVer)
                .SetFileVersion(GitVersion.AssemblySemFileVer)
                .SetInformationalVersion(GitVersion.InformationalVersion) );
        });

    Target RunInspectCode => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            var arguments = $"MyPackage.slnx -o={ArtifactsDirectory / "CodeIssues.sarif"} --no-build --dotnetcoresdk=10.0.100";

            if (OperatingSystem.IsWindows())
            {
                InspectCode(arguments);
            }
            else
            {
                InspectCodeUnix(arguments);
            }
        });

    Target RunTests => _ => _
        .DependsOn(Compile, RunInspectCode)
        .Executes(() =>
        {
            TestResultsDirectory.CreateOrCleanDirectory();
            var project = Solution.GetProject("MyPackage.Specs");

            // The .NET Framework tests can only run on Windows
            string[] frameworks = project.GetTargetFrameworks()
                .Where(framework => OperatingSystem.IsWindows() || !framework.StartsWith("net4"))
                .ToArray();

            DotNetTest(s => s
                // We run tests in debug mode so that Fluent Assertions can show the names of variables
                .SetConfiguration(Configuration.Debug)
                // To prevent the machine language to affect tests sensitive to the current thread's culture
                .SetProcessEnvironmentVariable("DOTNET_CLI_UI_LANGUAGE", "en-US")
                .SetDataCollector("XPlat Code Coverage")
                .SetCollectCoverage(true)
                .SetCoverletOutputFormat(CoverletOutputFormat.cobertura)
                .SetResultsDirectory(TestResultsDirectory)
                .SetProjectFile(project)
                .CombineWith(frameworks,
                    (ss, framework) => ss
                        .SetFramework(framework)
                        .AddLoggers($"trx;LogFileName={framework}.trx")
                ));

            foreach (string framework in frameworks)
            {
                AssertTestsWereRun(framework);
            }
        });

    /// <summary>
    /// Fails the build if no tests were run for the given framework, because <c>dotnet test</c> itself succeeds in that case.
    /// </summary>
    void AssertTestsWereRun(string framework)
    {
        AbsolutePath resultsFile = TestResultsDirectory / $"{framework}.trx";

        bool hasTests = resultsFile.FileExists() && XDocument.Load(resultsFile)
            .Descendants()
            .Any(element => element.Name.LocalName == "UnitTestResult");

        Assert.True(hasTests, $"No tests were run for {framework}");
    }

    Target ApiChecks => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            var project = Solution.GetProject("MyPackage.ApiVerificationTests");

            DotNetTest(s => s
                .SetConfiguration(Configuration)
                .SetProcessEnvironmentVariable("DOTNET_CLI_UI_LANGUAGE", "en-US")
                .SetResultsDirectory(TestResultsDirectory)
                .SetProjectFile(project)
                .AddLoggers($"trx;LogFileName={project!.Name}.trx"));
        });

//#if (benchmarks)
    [Parameter("The filter that selects the benchmarks to run - Default is '*' (all benchmarks)")]
    readonly string BenchmarkFilter = "*";

    AbsolutePath BenchmarkResultsDirectory => ArtifactsDirectory / "Benchmarks";

    // Not part of the Default target on purpose. Benchmarks are slow and their results are meaningless on shared CI agents.
    Target RunBenchmarks => _ => _
        .Executes(() =>
        {
            DotNetRun(s => s
                .SetProjectFile(Solution.GetProject("MyPackage.Benchmarks"))
                // BenchmarkDotNet refuses to run on non-optimized builds
                .SetConfiguration(Configuration.Release)
                .SetApplicationArguments("--filter", BenchmarkFilter, "--artifacts", BenchmarkResultsDirectory));

            Information("Benchmark results: {directory}", BenchmarkResultsDirectory / "results");
        });

//#endif
    AbsolutePath MutationResultsDirectory => ArtifactsDirectory / "Mutation";

    // Not part of the Default target on purpose. Mutation testing takes many times longer than running the tests.
    // Thresholds and the target framework are configured in stryker-config.json.
    Target RunMutationTests => _ => _
        .Executes(() =>
        {
            DotNet("tool restore", workingDirectory: RootDirectory);
            DotNet($"dotnet-stryker --output {MutationResultsDirectory}", workingDirectory: RootDirectory);

            Information("Mutation report: {directory}", MutationResultsDirectory / "reports");
        });

    Target ScanPackages => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            Environment.SetEnvironmentVariable("GITHUB_API_KEY", GitHubApiKey);
            PackageGuard($"--config-path={RootDirectory / ".packageguard" / "config.json"} --use-caching " +
                $"--report-risk {ArtifactsDirectory / "PackageRisk.sarif"} " +
                $"--sbom cyclonedx --sbom-output {ArtifactsDirectory / "bom.json"} " +
                $"{RootDirectory}");
        });

    Target GenerateCodeCoverageReport => _ => _
        .DependsOn(RunTests)
        .Executes(() =>
        {
{{~ if azdo ~}}
            ReportGenerator(s => s
				.AddReports(TestResultsDirectory / "**/coverage.cobertura.xml")
                .SetReportTypes(ReportTypes.HtmlInline_AzurePipelines_Light)
                .SetTargetDirectory(ArtifactsDirectory / "html")
                .AddFileFilters("-*.g.cs"));

            ReportGenerator(s => s
				.AddReports(TestResultsDirectory / "**/coverage.cobertura.xml")
                .SetReportTypes(ReportTypes.Cobertura)
                .SetTargetDirectory(TestResultsDirectory)
                .AddFileFilters("-*.g.cs"));
{{~ else ~}}
            ReportGenerator(s => s
				.AddReports(TestResultsDirectory / "**/coverage.cobertura.xml")
                .AddReportTypes(ReportTypes.lcov, ReportTypes.Html, ReportTypes.SonarQube)
                .SetTargetDirectory(TestResultsDirectory / "reports")
                .AddFileFilters("-*.g.cs"));

            string link = TestResultsDirectory / "reports" / "index.html";
            Information($"Code coverage report: \x1b]8;;file://{link.Replace('\\', '/')}\x1b\\{link}\x1b]8;;\x1b\\");
{{~ end ~}}
        });

{{~ if azdo ~}}
    Target PublishTestResults => _ => _
        .DependsOn(GenerateCodeCoverageReport)
        .OnlyWhenStatic(() => Host is AzurePipelines)
        .Executes(() =>
        {
            var testResults = TestResultsDirectory
                    .GlobDirectories("**/*.trx")
                    .Select(t => t.ToString())
                    .ToArray();

            Information($"Publishing .trx files to Azure Pipelines");

            AzurePipelines.Instance.PublishTestResults(
                ".NET tests",
                AzurePipelinesTestResultsType.VSTest, testResults);

            Information($"Publishing Cobertura {CoverageResultsFile!.Name} to Azure Pipelines");

            AzurePipelines.Instance.PublishCodeCoverage(
                AzurePipelinesCodeCoverageToolType.Cobertura,
                CoverageResultsFile.ToString(),
                ArtifactsDirectory / "html");
        });
{{~ end ~}}

    Target PreparePackageReadme => _ => _
        .Executes(() =>
        {
            var content = (RootDirectory / "README.md").ReadAllText();
            var sections = content.Split(["\n## "], StringSplitOptions.RemoveEmptyEntries);

            string[] headersToInclude =
            [
                "About",
                "How do I use it",
                "Quick Start",
                "Additional notes",
                "Versioning",
                "Credits"
            ];

            var readmeContent = "## " + string.Join("\n## ", sections
                .Where(section => headersToInclude.Any(header => section.StartsWith(header, StringComparison.OrdinalIgnoreCase))));

            (ArtifactsDirectory / "Readme.md").WriteAllText(readmeContent);
        });

{{~ if !azdo ~}}
    Target SonarEnd => _ => _
        .DependsOn(RunTests, GenerateCodeCoverageReport, ApiChecks)
        .OnlyWhenDynamic(() => UseSonarCloud)
        .Executes(() =>
        {
            SonarScannerEnd(s => s
                .SetToken(SonarToken));
        });
{{~ end ~}}

    Target Pack => _ => _
        .DependsOn(ScanPackages)
        .DependsOn(PreparePackageReadme)
        .DependsOn(CalculateNugetVersion)
        .DependsOn(ApiChecks)
        .DependsOn(GenerateCodeCoverageReport)
        {{~ if azdo }}.DependsOn(PublishTestResults){{~ end ~}}
{{~ if !azdo ~}}
        .DependsOn(SonarEnd)
{{~ end ~}}
        .Executes(() =>
        {
            ReportSummary(s => s
                .WhenNotNull(SemVer, (c, semVer) => c
                    .AddPair("Packed version", semVer)));

            // Because of limitations in the template package that was used to create this build script,
            // we need to rename the nuspec files back to .nuspec files.
            RootDirectory.GlobFiles("**/nuspec").ForEach(p =>
            {
                p.Rename(".nuspec", ExistsPolicy.FileOverwrite);
            });

            DotNetPack(s => s
                .SetProject(Solution.GetProject("MyPackage"))
                .SetOutputDirectory(ArtifactsDirectory)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .EnableNoLogo()
                .EnableNoRestore()
                .EnableContinuousIntegrationBuild() // Necessary for deterministic builds
                .SetVersion(SemVer));
        });

    // Restores the packed package from a local feed into a consumer project that targets the same frameworks
    // as the package, so that a package that only works on some of them is caught before it is published.
    Target SmokeTestPackage => _ => _
        .DependsOn(Pack)
        .Executes(() =>
        {
            var smokeTestDirectory = ArtifactsDirectory / "SmokeTest";
            smokeTestDirectory.CreateOrCleanDirectory();

            // Keep the repository's Directory.Build.* files (analyzers, warnings as errors) out of the consumer
            (smokeTestDirectory / "Directory.Build.props").WriteAllText("<Project />");
            (smokeTestDirectory / "Directory.Build.targets").WriteAllText("<Project />");

            (smokeTestDirectory / "nuget.config").WriteAllText($"""
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="local" value="{ArtifactsDirectory}" />
                    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
                  </packageSources>
                </configuration>
                """);

            var frameworks = string.Join(';', Solution.GetProject("MyPackage").GetTargetFrameworks());

            (smokeTestDirectory / "SmokeTest.csproj").WriteAllText($"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFrameworks>{frameworks}</TargetFrameworks>
                    <LangVersion>latest</LangVersion>
                    <!-- Keep the assemblies in the local package cache from being used as references -->
                    <DefaultItemExcludes>$(DefaultItemExcludes);packages/**</DefaultItemExcludes>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="MyPackage" Version="{SemVer}" />
                  </ItemGroup>
                </Project>
                """);

            (smokeTestDirectory / "Consumer.cs").WriteAllText("""
                public static class Consumer
                {
                    public static object Create() => new MyPackage.MyClass();
                }
                """);

            DotNetBuild(s => s
                .SetProjectFile(smokeTestDirectory / "SmokeTest.csproj")
                .SetConfiguration(Configuration)
                .EnableNoLogo()
                // Don't let a previously restored version of the package hide a broken one
                .SetProcessEnvironmentVariable("NUGET_PACKAGES", smokeTestDirectory / "packages"));
        });

{{~ if azdo ~}}
    Target UploadPackageAsPipelineArtifact => _ => _
        .OnlyWhenStatic(() => Host is AzurePipelines)
        .OnlyWhenStatic(() => IsServerBuild)
        .DependsOn(Pack)
        .Executes(() =>
        {
            AbsolutePath packageFile = ArtifactsDirectory.GlobFiles("*.nupkg")
                .SingleOrError("Expected exactly one file to be found, found none or multiple files");

            Information($"Uploading artifact ${packageFile!.Name} to Azure Pipelines");

            AzurePipelines.Instance.UploadArtifacts("drop", "package", packageFile!);
        });
{{~ end ~}}

    Target Push => _ => _
{{~ if azdo ~}}
        .OnlyWhenStatic(() => IsServerBuild)
        .OnlyWhenStatic(() => !IsPullRequest)
        .DependsOn(UploadPackageAsPipelineArtifact)
{{~ end ~}}
        .DependsOn(Pack)
        .DependsOn(SmokeTestPackage)
        .OnlyWhenDynamic(() => IsTag)
        .ProceedAfterFailure()
        .Executes(() =>
        {
            var packages = ArtifactsDirectory.GlobFiles("*.nupkg");

            Assert.NotEmpty(packages);

            DotNetNuGetPush(s => s
                .SetApiKey(NugetArtifactsApiKey)
                .EnableSkipDuplicate()
                .SetSource(NugetArtifactsApiUri)
                .EnableNoSymbols()
                .CombineWith(packages,
                    (v, path) => v.SetTargetPath(path)));
        });

    Target Default => _ => _
		.DependsOn(Pack)
		.DependsOn(SmokeTestPackage)
{{~ if azdo ~}}
		.DependsOn(UploadPackageAsPipelineArtifact)
{{~ end ~}}
        .DependsOn(Push);

{{~ if azdo ~}}
	bool IsPullRequest => BranchSpec.Contains("/pull/");
{{~ else ~}}
    bool IsPullRequest => GitHubActions?.IsPullRequest ?? false;
{{~ end ~}}

    bool IsTag => BranchSpec != null && BranchSpec.Contains("refs/tags", StringComparison.OrdinalIgnoreCase);
}
