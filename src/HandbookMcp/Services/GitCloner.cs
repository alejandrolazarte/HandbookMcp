using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace HandbookMcp.Services;

public static class GitCloner
{
    public static async Task<string> CloneAsync(string repoUrl, ILogger logger, string? targetPath = null)
    {
        if (string.IsNullOrWhiteSpace(repoUrl))
            throw new ArgumentException("repoUrl must be provided", nameof(repoUrl));

        targetPath ??= Path.Combine(Directory.GetCurrentDirectory(), Path.GetFileName(repoUrl));

        if (Directory.Exists(targetPath))
        {
            logger.LogInformation("Target path {TargetPath} already exists. Skipping clone.", targetPath);
            return targetPath;
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = $"clone {repoUrl} {targetPath}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new Exception($"Git clone failed with exit code {process.ExitCode}");
        }

        return targetPath;
    }
}
