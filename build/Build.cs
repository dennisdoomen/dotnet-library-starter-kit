using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using Fallout.Common;
using Fallout.Common.CI.GitHubActions;
using Fallout.Common.IO;
using Fallout.Solutions;
using Fallout.Common.Tooling;
using Fallout.Common.Tools.DotNet;
using Fallout.Common.Tools.GitVersion;
using Fallout.Common.Tools.PowerShell;
using Fallout.Common.Utilities;
using Fallout.Common.Utilities.Collections;
using Scriban;
using static Fallout.Common.Tools.DotNet.DotNetTasks;
using static Serilog.Log;

class Build : FalloutBuild
{
    static readonly string[] TemplateVariantNames =
        ["Normal", "SourceOnly", "NormalOss", "SourceOnlyOss", "NormalAzdo", "SourceOnlyAzdo"];

    /// Support plugins are available for:
    ///   - JetBrains ReSharper        https://nuke.build/resharper
    ///   - JetBrains Rider            https://nuke.build/rider
    ///   - Microsoft VisualStudio     https://nuke.build/visualstudio
    ///   - Microsoft VSCode           https://nuke.build/vscode
    public static int Main() => Execute<Build>(x => x.Default);

    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    [Parameter("The key to push to Nuget")]
    [Secret]
    readonly string NuGetApiKey;

    [Parameter("The key to use for scanning packages on GitHub")]
    [Secret]
    readonly string GitHubApiKey;

    [Parameter("The tag of dennisdoomen/CSharpGuidelines to download skills from")]
    readonly string CSharpGuidelinesVersion = "6.0.0";

    [Parameter("The branch, tag or commit of dennisdoomen/skills to download skills from")]
    readonly string SkillsVersion = "main";

    [Solution(GenerateProjects = true)]
    readonly Solution Solution;

    [GitVersion(Framework = "net10.0", NoFetch = true)]
    readonly GitVersion GitVersion;

    GitHubActions GitHubActions => GitHubActions.Instance;

    string BranchSpec => GitHubActions?.Ref;

    string BuildNumber => GitHubActions?.RunNumber.ToString();

    AbsolutePath ArtifactsDirectory => RootDirectory / "Artifacts";

    [PathVariable]
    readonly Tool Pwsh;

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

    Target PrepareTemplates => _ => _
        .Executes(() =>
        {
            AbsolutePath templateSource = RootDirectory / "templates" / "Source";

            foreach (AbsolutePath file in templateSource.GlobFiles("**/*"))
            {
                RelativePath relativePathTo = templateSource.GetRelativePathTo(file);
                string content = file.ReadAllText();

                Information("Processing {File}", file);

                var template = Template.Parse(content, file);

                AbsolutePath templateDirectory = ArtifactsDirectory / "templates";
                template.RenderToFileIfNotEmpty(templateDirectory / "Normal" / relativePathTo, new
                {
                    SourceOnly = false,
                    OpenSource = false,
                });

                template.RenderToFileIfNotEmpty(templateDirectory / "NormalOss" / relativePathTo, new
                {
                    SourceOnly = false,
                    OpenSource = true
                });

                template.RenderToFileIfNotEmpty(templateDirectory / "SourceOnly" / relativePathTo, new
                {
                    SourceOnly = true
                });

                template.RenderToFileIfNotEmpty(templateDirectory / "SourceOnlyOss" / relativePathTo, new
                {
                    SourceOnly = true,
                    OpenSource = true
                });

                template.RenderToFileIfNotEmpty(templateDirectory / "NormalAzdo" / relativePathTo, new
                {
                    Azdo = true
                }, [".github"]);

                template.RenderToFileIfNotEmpty(templateDirectory / "SourceOnlyAzdo" / relativePathTo, new
                {
                    SourceOnly = true,
                    Azdo = true
                }, [".github"]);
            }
        });

    Target DownloadCSharpGuidelinesSkills => _ => _
        .DependsOn(PrepareTemplates)
        .Executes(async () =>
        {
            Information("Downloading CSharpGuidelines skills for version {Version}", CSharpGuidelinesVersion);

            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Nuke-Build/1.0");

            if (!string.IsNullOrEmpty(GitHubApiKey))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GitHubApiKey);
            }

            string rawBase = $"https://raw.githubusercontent.com/dennisdoomen/CSharpGuidelines/{CSharpGuidelinesVersion}/Skills/csharp-guidelines/SKILL.md";

            // Download SKILL.md once
            string skillContent = await client.GetStringAsync(rawBase);

            // List reference files once via GitHub API
            string refsApiUrl = $"https://api.github.com/repos/dennisdoomen/CSharpGuidelines/contents/Skills/csharp-guidelines/references?ref={CSharpGuidelinesVersion}";
            string refsJson = await client.GetStringAsync(refsApiUrl);

            using var refsDoc = JsonDocument.Parse(refsJson);
            var referenceFiles = refsDoc.RootElement.EnumerateArray()
                .Select(e => (
                    Name: e.GetProperty("name").GetString()!,
                    DownloadUrl: e.GetProperty("download_url").GetString()!))
                .ToArray();

            var referenceContents = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var (name, downloadUrl) in referenceFiles)
            {
                referenceContents[name] = await client.GetStringAsync(downloadUrl);
                Information("Downloaded reference file {File}", name);
            }

            // Write into every template variant
            foreach (string variant in TemplateVariantNames)
            {
                var skillsDir = ArtifactsDirectory / "templates" / variant / ".agents" / "skills" / "csharp-guidelines";
                skillsDir.CreateOrCleanDirectory();

                (skillsDir / "SKILL.md").WriteAllText(skillContent);

                var refsDir = skillsDir / "references";
                refsDir.CreateDirectory();

                foreach (var (name, content) in referenceContents)
                {
                    (refsDir / name).WriteAllText(content);
                }

                Information("Wrote CSharpGuidelines skills to {Variant}", variant);
            }
        });

    Target DownloadSkills => _ => _
        .DependsOn(PrepareTemplates)
        .Executes(async () =>
        {
            Information("Downloading skills from dennisdoomen/skills at {Version}", SkillsVersion);

            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Nuke-Build/1.0");

            if (!string.IsNullOrEmpty(GitHubApiKey))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", GitHubApiKey);
            }

            string treeJson = await client.GetStringAsync(
                $"https://api.github.com/repos/dennisdoomen/skills/git/trees/{SkillsVersion}?recursive=1");

            using var treeDoc = JsonDocument.Parse(treeJson);
            var files = treeDoc.RootElement.GetProperty("tree").EnumerateArray()
                .Where(e => e.GetProperty("type").GetString() == "blob")
                .Select(e => e.GetProperty("path").GetString()!)
                .Where(path => path.StartsWith("skills/", StringComparison.Ordinal))
                .Where(path => !path.StartsWith("skills/http-api-guidelines/", StringComparison.Ordinal))
                .ToArray();

            var contents = new System.Collections.Generic.Dictionary<string, string>();
            foreach (string path in files)
            {
                contents[path["skills/".Length..]] =
                    await client.GetStringAsync($"https://raw.githubusercontent.com/dennisdoomen/skills/{SkillsVersion}/{path}");

                Information("Downloaded {File}", path);
            }

            foreach (string variant in TemplateVariantNames)
            {
                var skillsDir = ArtifactsDirectory / "templates" / variant / ".agents" / "skills";

                foreach (var (relativePath, content) in contents)
                {
                    var file = skillsDir / relativePath;
                    file.Parent.CreateDirectory();
                    file.WriteAllText(content);
                }

                Information("Wrote skills to {Variant}", variant);
            }
        });

    Target Compile => _ => _
        .DependsOn(CalculateNugetVersion)
        .DependsOn(DownloadCSharpGuidelinesSkills)
        .DependsOn(DownloadSkills)
        .Executes(() =>
        {
            ReportSummary(s => s
                .WhenNotNull(SemVer, (summary, semVer) => summary
                    .AddPair("Version", semVer)));

            DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration)
                .EnableNoLogo()
                .EnableNoCache()
                .SetAssemblyVersion(GitVersion.AssemblySemVer)
                .SetFileVersion(GitVersion.AssemblySemFileVer)
                .SetInformationalVersion(GitVersion.InformationalVersion));
        });

    Target PreparePackageReadme => _ => _
        .Executes(() =>
        {
            ArtifactsDirectory.CreateOrCleanDirectory();

            var content = (RootDirectory / "README.md").ReadAllText();
            var sections = content.Split(["\n## "], StringSplitOptions.RemoveEmptyEntries);

            string[] headersToInclude =
            [
                "About",
                "How do I use it",
                "Additional things",
                "Versioning",
                "Credits",
                "Support",
                "You may also like"
            ];

            var readmeContent = "## " + string.Join("\n## ", sections
                .Where(section => headersToInclude.Any(header => section.StartsWith(header, StringComparison.OrdinalIgnoreCase))));

            (ArtifactsDirectory / "Readme.md").WriteAllText(readmeContent);
        });

    Target Pack => _ => _
        .DependsOn(Compile)
        .DependsOn(PreparePackageReadme)
        .Executes(() =>
        {
            ReportSummary(s => s
                .WhenNotNull(SemVer, (c, semVer) => c
                    .AddPair("Packed version", semVer)));

            DotNetPack(s => s
                .SetProject(Solution)
                .SetOutputDirectory(ArtifactsDirectory)
                .SetConfiguration(Configuration)
                .EnableNoBuild()
                .EnableNoLogo()
                .EnableNoRestore()
                .EnableContinuousIntegrationBuild() // Necessary for deterministic builds
                .SetVersion(SemVer));
        });

    Target TestPackageInstallation => _ => _
        .DependsOn(Pack)
        .Executes(() =>
        {
            var packageFile = ArtifactsDirectory.GlobFiles("*.nupkg").OrderByDescending(x => x.ToString()).First();
            var testDirectory = ArtifactsDirectory / "install";

            testDirectory.DeleteDirectory();

            try
            {
                // Clean up any previous test directory
                testDirectory.DeleteDirectory();
                testDirectory.CreateDirectory();

                Information("Installing package: {Package}", packageFile);

                // First, try to uninstall any existing package with the same name
                try
                {
                    DotNet($"new uninstall DotNetLibraryPackageTemplates", workingDirectory: testDirectory, logOutput: false);
                }
                catch
                {
                    // Ignore errors if the package isn't installed
                }

                // Install the locally built package with force flag
                DotNet($"new install {packageFile} --force", workingDirectory: testDirectory);

                // Test each template variant by creating and building a test project. The short names are read from
                // the rendered template.json files, so a newly added variant cannot be forgotten here.
                string[] templateShortNames = TemplateVariantNames
                    .Select(name => ArtifactsDirectory / "templates" / name / ".template.config" / "template.json")
                    .Select(templateJsonFile => JsonDocument.Parse(templateJsonFile.ReadAllText())
                        .RootElement.GetProperty("shortName").GetString())
                    .ToArray();

                // The Azure DevOps templates require an organization and project, which also exercises their
                // symbol replacement. The OSS templates are additionally tested with the optional benchmarks flag.
                string[] templateArguments = templateShortNames
                    .Select(shortName => shortName.StartsWith("azdo-", StringComparison.Ordinal)
                        ? $"{shortName} --organization TestOrganization --projectName TestProject"
                        : shortName)
                    .Concat([
                        "oss-nuget-class-library-sln --benchmarks true",
                        "oss-source-only-nuget-class-library-sln --benchmarks true"
                    ])
                    .ToArray();

                foreach (string templateArgument in templateArguments)
                {
                    string shortName = templateArgument.Split(' ')[0];
                    bool isAzdo = shortName.StartsWith("azdo-", StringComparison.Ordinal);

                    var projectTestDirectory = testDirectory / $"solution";
                    projectTestDirectory.DeleteDirectory();
                    projectTestDirectory.CreateDirectory();

                    Information("Testing template: {Template}", templateArgument);

                    // Create project from template
                    DotNet($"new {templateArgument:nq} --name TestLibrary --force", workingDirectory: projectTestDirectory);

                    // Build the generated project to ensure it compiles without errors
                    // Note: template uses preferNameDirectory=true, so project is created in TestLibrary subdirectory
                    var actualProjectDirectory = projectTestDirectory / "TestLibrary";

                    DotNet("build", workingDirectory: actualProjectDirectory);
                    Information("Successfully built project from template: {Template}", templateArgument);

                    if (templateArgument == "oss-nuget-class-library-sln")
                    {
                        Pwsh("-NoProfile -File ./build.ps1 RunMutationTests", workingDirectory: actualProjectDirectory);
                        Assert.True((actualProjectDirectory / "Artifacts" / "Mutation" / "reports" / "mutation-report.html").FileExists(),
                            "Mutation testing did not generate an HTML report");
                    }

                    // Check if the basic project structure was created correctly
                    if ((actualProjectDirectory / $"TestLibrary.slnx").FileExists() ||
                        (actualProjectDirectory / $"TestLibrary").DirectoryExists())
                    {
                        Information("Project structure was created successfully for template: {Template}", templateArgument);
                    }
                    else
                    {
                        Error($"Template {templateArgument} failed to create proper project structure");
                    }

                    if (isAzdo)
                    {
                        AssertAzdoReplacements(actualProjectDirectory, "TestOrganization", "TestProject");
                    }
                    else
                    {
                        AssertDependencyUpdater(actualProjectDirectory, expectDependabot: true);
                    }
                }

                // Verify that choosing Renovate replaces the Dependabot configuration
                var renovateTestDirectory = testDirectory / "renovate";
                renovateTestDirectory.DeleteDirectory();
                renovateTestDirectory.CreateDirectory();

                DotNet("new oss-nuget-class-library-sln --name TestLibrary --dependency-updater renovate --force",
                    workingDirectory: renovateTestDirectory);

                AssertDependencyUpdater(renovateTestDirectory / "TestLibrary", expectDependabot: false);

                Information("All template installations and builds completed successfully");

                TestAdoptionByExistingLibrary(testDirectory / "existing");
            }
            finally
            {
                // Clean up: uninstall the package and remove test directory
                try
                {
                    DotNet($"new uninstall DotNetLibraryPackageTemplates");
                    Information("Uninstalled package: DotNetLibraryPackageTemplates");
                }
                catch (Exception e)
                {
                    Warning("Failed to uninstall package DotNetLibraryPackageTemplates: {Error}", e.Message);
                }
            }
        });

    /// <summary>
    /// Runs Adopt-StarterKit.ps1 against a minimal existing library and checks that the build script and the
    /// API verification tests work, so that the adoption guide doesn't silently go stale.
    /// </summary>
    void TestAdoptionByExistingLibrary(AbsolutePath repositoryDirectory)
    {
        const string libraryName = "Acme.Widgets";

        Information("Testing adoption of the starter kit by an existing library");

        repositoryDirectory.CreateOrCleanDirectory();

        DotNet($"new sln --name {libraryName}", workingDirectory: repositoryDirectory);
        DotNet($"new classlib --name {libraryName} --output {libraryName} --framework net10.0", workingDirectory: repositoryDirectory);
        DotNet($"sln {libraryName}.slnx add {libraryName}/{libraryName}.csproj", workingDirectory: repositoryDirectory);

        // We don't create a separate Git repository, so that GitVersion uses the history of this repository.
        // In a nested repository, GitVersion would look for the pull request branch that GitHub Actions reports.
        Pwsh($"-NoProfile -File {RootDirectory / "Adopt-StarterKit.ps1"} -Template nooss-nuget-class-library-sln -Name {libraryName}",
            workingDirectory: repositoryDirectory);

        // The first run creates the received API snapshot, which we then accept
        try
        {
            Pwsh("-NoProfile -File ./build.ps1 ApiChecks", workingDirectory: repositoryDirectory, logOutput: false);
        }
        catch (ProcessException)
        {
            // Expected, because there is no approved API snapshot yet
        }

        Pwsh("-NoProfile -File ./AcceptApiChanges.ps1", workingDirectory: repositoryDirectory);
        Pwsh("-NoProfile -File ./build.ps1 ApiChecks", workingDirectory: repositoryDirectory);

        Information("Successfully adopted the starter kit in an existing library");
    }

    Target TestTemplateBuild => _ => _
        .DependsOn(Pack)
        .Executes(() =>
        {
            foreach (string name in TemplateVariantNames)
            {
                var templateDirectory = ArtifactsDirectory / "templates" / name;

                // Only include the ScanPackages step for the Normal template to speed up the build and avoid rate limiting issues
                string additionalOption = name == "Normal" ? "" : " -skip ScanPackages";

                Environment.SetEnvironmentVariable("GitHubApiKey", GitHubApiKey);
                PowerShellTasks.PowerShell($"./build.ps1 Pack {additionalOption}", workingDirectory: templateDirectory);

                Assert.NotEmpty((templateDirectory / "Artifacts").GlobFiles("*.nupkg"));
            }
        });

    Target Push => _ => _
        .DependsOn(Pack)
        .DependsOn(TestPackageInstallation)
        .DependsOn(TestTemplateBuild)
        .OnlyWhenDynamic(() => IsTag)
        .ProceedAfterFailure()
        .Executes(() =>
        {
            var packages = ArtifactsDirectory.GlobFiles("*.nupkg");

            Assert.NotEmpty(packages);

            DotNetNuGetPush(s => s
                .SetApiKey(NuGetApiKey)
                .EnableSkipDuplicate()
                .SetSource("https://api.nuget.org/v3/index.json")
                .EnableNoSymbols()
                .CombineWith(packages,
                    (v, path) => v.SetTargetPath(path)));
        });

    Target Default => _ => _
        .DependsOn(Push);

    static void AssertDependencyUpdater(AbsolutePath projectDirectory, bool expectDependabot)
    {
        bool hasDependabot = (projectDirectory / ".github" / "dependabot.yml").FileExists();
        bool hasRenovate = (projectDirectory / ".github" / "renovate.json").FileExists();

        Assert.True(hasDependabot == expectDependabot && hasRenovate != expectDependabot,
            $"Expected only {(expectDependabot ? "dependabot.yml" : "renovate.json")} in {projectDirectory}, " +
            $"but found dependabot.yml={hasDependabot} and renovate.json={hasRenovate}");
    }

    static void AssertAzdoReplacements(AbsolutePath projectDirectory, string organization, string project)
    {
        // Build/Build.cs is present in both the normal and source-only Azdo variants, unlike the main .csproj,
        // whose "Package info" property group (which contains the RepositoryUrl) is only rendered for non-source-only.
        var buildScriptFile = projectDirectory / "Build" / "Build.cs";
        string content = buildScriptFile.ReadAllText();

        Assert.True(content.Contains($"{organization}/{project}", StringComparison.Ordinal),
            $"Expected {buildScriptFile} to reference organization '{organization}' and project '{project}'");
    }

    bool IsPullRequest =>GitHubActions?.IsPullRequest ?? false;

    bool IsTag => BranchSpec != null && BranchSpec.Contains("refs/tags", StringComparison.OrdinalIgnoreCase);
}
