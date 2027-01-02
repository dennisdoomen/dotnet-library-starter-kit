using System;
using System.Linq;
using Fallout.Common.IO;
using Scriban;
using Serilog;

internal static class TemplateExtensions
{
    public static void RenderToFileIfNotEmpty(this Template template, AbsolutePath targetPath, object model, params string[] foldersToExclude)
    {
        if (IsInExcludedFolder(targetPath, foldersToExclude))
        {
            return;
        }

        targetPath.Parent.CreateDirectory();

        string content = template.Render(model);

        if (!string.IsNullOrWhiteSpace(content))
        {
            Log.Information("Rendering to {target}", targetPath);

            targetPath.WriteAllText(content);
        }
        else
        {
            Log.Information("Skipping writing to {target} as the content is empty", targetPath);
        }
    }

    /// <summary>
    /// Detects binary files the same way as Git does, by looking for a NUL byte.
    /// </summary>
    public static bool IsBinaryFile(this AbsolutePath file) => file.ReadAllBytes().Contains((byte)0);

    public static void CopyBinaryFileTo(this AbsolutePath file, AbsolutePath targetPath, params string[] foldersToExclude)
    {
        if (IsInExcludedFolder(targetPath, foldersToExclude))
        {
            return;
        }

        Log.Information("Copying to {target}", targetPath);

        targetPath.Parent.CreateDirectory();
        targetPath.WriteAllBytes(file.ReadAllBytes());
    }

    private static bool IsInExcludedFolder(AbsolutePath targetPath, string[] foldersToExclude) =>
        foldersToExclude.Any(f => targetPath.ToString().Contains(f, StringComparison.OrdinalIgnoreCase));
}
