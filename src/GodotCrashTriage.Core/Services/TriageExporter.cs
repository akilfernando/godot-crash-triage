using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using GodotCrashTriage.Core.Abstractions;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Services;

public class TriageExporter : ITriageExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public string ExportToJson(TriageSummary summary)
    {
        if (summary == null) throw new ArgumentNullException(nameof(summary));
        return JsonSerializer.Serialize(summary, JsonOptions);
    }

    public string ExportToSummaryText(TriageSummary summary)
    {
        if (summary == null) throw new ArgumentNullException(nameof(summary));

        var sb = new StringBuilder();
        sb.AppendLine("==================================================================");
        sb.AppendLine("               GODOT 4 CRASH TRIAGE SUMMARY REPORT                ");
        sb.AppendLine("==================================================================");
        sb.AppendLine($"Processed At    : {summary.ProcessingTime:yyyy-MM-dd HH:mm:ss UTC}");
        sb.AppendLine($"Total Processed : {summary.TotalFilesProcessed} files");
        sb.AppendLine($"Valid Crashes   : {summary.ValidCrashReports}");
        sb.AppendLine($"Invalid Files   : {summary.InvalidFilesCount}");
        sb.AppendLine($"Total Clusters  : {summary.TotalClusters}");
        sb.AppendLine("==================================================================");
        sb.AppendLine();

        if (summary.InvalidFilesCount > 0)
        {
            sb.AppendLine("WARNINGS / INVALID FILES:");
            foreach (var inv in summary.InvalidFiles)
            {
                sb.AppendLine($"  - {inv}");
            }
            sb.AppendLine();
        }

        sb.AppendLine("CRASH CLUSTERS:");
        sb.AppendLine("------------------------------------------------------------------");

        foreach (var cluster in summary.Clusters)
        {
            var rep = cluster.RepresentativeCrash;
            sb.AppendLine($"Cluster ID  : {cluster.ClusterId}");
            sb.AppendLine($"Title       : {cluster.PrimaryTitle}");
            sb.AppendLine($"Severity    : {cluster.Severity.ToString().ToUpperInvariant()} [{string.Join(", ", cluster.SeverityTags)}]");
            sb.AppendLine($"Frequency   : {cluster.Count} crash report(s)");
            sb.AppendLine($"Avg Sim     : {cluster.AverageSimilarity:P1}");
            sb.AppendLine($"Engine      : {rep.Metadata.EngineVersion}");
            sb.AppendLine($"OS          : {rep.Metadata.OperatingSystem}");
            sb.AppendLine($"Error Code  : {rep.Metadata.ErrorCode}");
            sb.AppendLine("Top Stack Frames:");
            for (int i = 0; i < Math.Min(3, rep.Frames.Count); i++)
            {
                var f = rep.Frames[i];
                sb.AppendLine($"  #{f.Index} {f.Function} ({f.FilePath}:{f.LineNumber})");
            }
            sb.AppendLine("------------------------------------------------------------------");
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
