using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.Threading.Tasks;
using GodotCrashTriage.Core.Models;
using GodotCrashTriage.Core.Services;

namespace GodotCrashTriage.Cli;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        var inputOption = new Option<string>(
            name: "--input",
            description: "Path to a crash log file or directory containing crash log files.")
        { IsRequired = true };
        inputOption.AddAlias("-i");

        var outputOption = new Option<string>(
            name: "--output",
            description: "Path to save the generated output file.")
        { IsRequired = true };
        outputOption.AddAlias("-o");

        var thresholdOption = new Option<double>(
            name: "--threshold",
            getDefaultValue: () => 0.7,
            description: "Similarity threshold between 0.0 and 1.0 for clustering crash reports.");
        thresholdOption.AddAlias("-t");

        var formatOption = new Option<string>(
            name: "--format",
            getDefaultValue: () => "json",
            description: "Output format: 'json' or 'summary'.");
        formatOption.AddAlias("-f");

        var rootCommand = new RootCommand("Godot 4 Crash Log Triage CLI & Clustering Tool");

        var triageCommand = new Command("triage", "Process and cluster Godot 4 crash logs")
        {
            inputOption,
            outputOption,
            thresholdOption,
            formatOption
        };

        triageCommand.SetHandler(
            (input, output, threshold, format) =>
            {
                int exitCode = RunTriage(input, output, threshold, format);
                Environment.ExitCode = exitCode;
            },
            inputOption, outputOption, thresholdOption, formatOption);

        rootCommand.AddCommand(triageCommand);

        // Also enable top-level invocation if triage argument is omitted or root command invoked directly
        rootCommand.SetHandler(
            (input, output, threshold, format) =>
            {
                int exitCode = RunTriage(input, output, threshold, format);
                Environment.ExitCode = exitCode;
            },
            inputOption, outputOption, thresholdOption, formatOption);

        return await rootCommand.InvokeAsync(args);
    }

    public static int RunTriage(string inputPath, string outputPath, double threshold, string format)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
        {
            Console.Error.WriteLine("Error: --input parameter is required.");
            return 1;
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            Console.Error.WriteLine("Error: --output parameter is required.");
            return 1;
        }

        if (threshold < 0.0 || threshold > 1.0)
        {
            Console.Error.WriteLine("Error: --threshold must be between 0.0 and 1.0.");
            return 1;
        }

        format = format.ToLowerInvariant();
        if (format != "json" && format != "summary")
        {
            Console.Error.WriteLine("Error: --format must be 'json' or 'summary'.");
            return 1;
        }

        var filesToProcess = new List<string>();

        if (File.Exists(inputPath))
        {
            filesToProcess.Add(inputPath);
        }
        else if (Directory.Exists(inputPath))
        {
            filesToProcess.AddRange(Directory.GetFiles(inputPath, "*.*", SearchOption.AllDirectories));
        }
        else
        {
            Console.Error.WriteLine($"Error: Input path '{inputPath}' does not exist.");
            return 1;
        }

        var parser = new GodotCrashParser();
        var clusterer = new CrashClusterer();
        var exporter = new TriageExporter();

        var reports = new List<CrashReport>();
        var invalidFiles = new List<string>();

        foreach (var filePath in filesToProcess)
        {
            try
            {
                string content = File.ReadAllText(filePath);
                if (parser.TryParse(content, filePath, out var report, out var errMsg))
                {
                    if (report != null)
                    {
                        reports.Add(report);
                    }
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"[Warning] Skipping invalid file '{filePath}': {errMsg}");
                    Console.ResetColor();
                    invalidFiles.Add($"{filePath}: {errMsg}");
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[Warning] Failed reading file '{filePath}': {ex.Message}");
                Console.ResetColor();
                invalidFiles.Add($"{filePath}: {ex.Message}");
            }
        }

        var clusters = clusterer.Cluster(reports, threshold);

        var summary = new TriageSummary
        {
            TotalFilesProcessed = filesToProcess.Count,
            ValidCrashReports = reports.Count,
            InvalidFilesCount = invalidFiles.Count,
            InvalidFiles = invalidFiles,
            TotalClusters = clusters.Count,
            Clusters = clusters,
            ProcessingTime = DateTimeOffset.UtcNow
        };

        string outputContent = format == "summary" ? exporter.ExportToSummaryText(summary) : exporter.ExportToJson(summary);

        try
        {
            var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            File.WriteAllText(outputPath, outputContent);
            Console.WriteLine($"Triage completed successfully. {reports.Count} valid crashes clustered into {clusters.Count} clusters.");
            Console.WriteLine($"Results saved to: {outputPath}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error writing output file '{outputPath}': {ex.Message}");
            return 1;
        }
    }
}
