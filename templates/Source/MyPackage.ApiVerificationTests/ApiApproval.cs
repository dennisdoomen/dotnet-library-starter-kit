using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml.Linq;
using System.Xml.XPath;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using Pathy;
using PublicApiGenerator;
using Xunit;

namespace MyPackage.ApiVerificationTests;

public class ApiApproval
{
    private static readonly ChainablePath SourcePath = ChainablePath.Current / ".." / ".." / ".." / "..";

    [Theory]
    [ClassData(typeof(TargetFrameworksTheoryData))]
    public void ApproveApi(string framework)
    {
        var configuration = typeof(ApiApproval).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var assemblyFile = SourcePath / "MyPackage" / "bin" / configuration / framework / "MyPackage.dll";
        var assembly = Assembly.LoadFile(assemblyFile);
        var publicApi = Normalize(assembly.GeneratePublicApi(options: null));

        var expected = ReadApprovedApi(publicApi, framework);

        var diff = InlineDiffBuilder.Diff(expected, publicApi);

        Assert.False(diff.HasDifferences, StringifyDiff(diff));
    }

    /// <summary>
    /// Removes the framework display name and ends the text with a newline, which keeps it in sync with the
    /// *.verified.txt files that the build's template rendering step always ends with a newline.
    /// </summary>
    private static string Normalize(string publicApi)
    {
        var lines = publicApi
            .Split(["\r\n", "\n"], StringSplitOptions.None)
            .Where(line => !line.Contains("FrameworkDisplayName", StringComparison.Ordinal));

        return string.Join("\n", lines) + "\n";
    }

    /// <summary>
    /// Writes the *.received.txt file that AcceptApiChanges promotes to *.verified.txt, and returns the approved API.
    /// </summary>
    private static string ReadApprovedApi(string publicApi, string framework, [CallerFilePath] string path = "")
    {
        var approvedDirectory = Path.Combine(Path.GetDirectoryName(path)!, "ApprovedApi");
        var receivedPath = Path.Combine(approvedDirectory, $"{framework}.received.txt");
        var verifiedPath = Path.Combine(approvedDirectory, $"{framework}.verified.txt");

        Directory.CreateDirectory(approvedDirectory);
        File.WriteAllText(receivedPath, publicApi, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        return File.Exists(verifiedPath) ? File.ReadAllText(verifiedPath).Replace("\r\n", "\n") : string.Empty;
    }

    private static string StringifyDiff(DiffPaneModel diff)
    {
        var builder = new StringBuilder();

        foreach (var line in diff.Lines.Where(line => line.Type != ChangeType.Unchanged))
        {
            builder.Append(line.Type == ChangeType.Inserted ? "+ " : "- ").AppendLine(line.Text);
        }

        return builder.ToString();
    }

    private class TargetFrameworksTheoryData : TheoryData<string>
    {
        public TargetFrameworksTheoryData()
        {
            var csproj = SourcePath / "MyPackage" / "MyPackage.csproj";
            var project = XDocument.Load(csproj);
            var targetFrameworks = project.XPathSelectElement("/Project/PropertyGroup/TargetFrameworks")
                ?? project.XPathSelectElement("/Project/PropertyGroup/TargetFramework");
            AddRange(targetFrameworks!.Value.Split(';'));
        }
    }
}
