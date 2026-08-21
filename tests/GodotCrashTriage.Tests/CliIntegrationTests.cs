using System;
using System.IO;
using GodotCrashTriage.Cli;
using Xunit;

namespace GodotCrashTriage.Tests;

public class CliIntegrationTests
{
    private static string GetSamplesDirectory()
    {
        string? dir = Directory.GetCurrentDirectory();
        while (!string.IsNullOrEmpty(dir) && !Directory.Exists(Path.Combine(dir, "samples")))
        {
            var parent = Directory.GetParent(dir);
            dir = parent?.FullName;
        }

        if (string.IsNullOrEmpty(dir))
        {
            throw new DirectoryNotFoundException("Could not locate 'samples' directory from current execution directory.");
        }

        return Path.Combine(dir, "samples");
    }

    [Fact]
    public void RunTriage_WithSamplesDirectory_GeneratesJsonAndSummaryFiles()
    {
        string samplesDir = GetSamplesDirectory();
        string jsonOut = Path.Combine(Path.GetTempPath(), "godot_triage_test_out.json");
        string summaryOut = Path.Combine(Path.GetTempPath(), "godot_triage_test_out.txt");

        try
        {
            int jsonExitCode = Program.RunTriage(samplesDir, jsonOut, 0.7, "json");
            Assert.Equal(0, jsonExitCode);
            Assert.True(File.Exists(jsonOut));
            Assert.True(new FileInfo(jsonOut).Length > 0);

            int summaryExitCode = Program.RunTriage(samplesDir, summaryOut, 0.7, "summary");
            Assert.Equal(0, summaryExitCode);
            Assert.True(File.Exists(summaryOut));
            Assert.True(new FileInfo(summaryOut).Length > 0);
        }
        finally
        {
            if (File.Exists(jsonOut)) File.Delete(jsonOut);
            if (File.Exists(summaryOut)) File.Delete(summaryOut);
        }
    }

    [Fact]
    public void RunTriage_WithInvalidInputPath_ReturnsNonZeroExitCode()
    {
        int exitCode = Program.RunTriage("non_existent_folder_xyz", "out.json", 0.7, "json");
        Assert.NotEqual(0, exitCode);
    }

    [Fact]
    public void RunTriage_WithInvalidThreshold_ReturnsNonZeroExitCode()
    {
        string samplesDir = GetSamplesDirectory();
        int exitCode = Program.RunTriage(samplesDir, "out.json", 1.5, "json");
        Assert.NotEqual(0, exitCode);
    }
}
