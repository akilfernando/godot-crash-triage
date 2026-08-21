using System.Collections.Generic;
using GodotCrashTriage.Core.Models;
using GodotCrashTriage.Core.Services;
using Xunit;

namespace GodotCrashTriage.Tests;

public class ExporterTests
{
    [Fact]
    public void ExportToJsonAndSummaryText_ProducesValidOutputs()
    {
        var summary = new TriageSummary
        {
            TotalFilesProcessed = 2,
            ValidCrashReports = 2,
            InvalidFilesCount = 0,
            TotalClusters = 1,
            Clusters = new List<CrashCluster>
            {
                new CrashCluster
                {
                    ClusterId = "cluster_001",
                    PrimaryTitle = "Null deref in SceneTree",
                    Severity = SeverityLevel.High,
                    SeverityTags = new List<string> { "high-severity", "scene-tree" },
                    Count = 2,
                    AverageSimilarity = 1.0,
                    RepresentativeCrash = new CrashReport
                    {
                        Metadata = new CrashMetadata
                        {
                            EngineVersion = "v4.2.1.stable.official",
                            OperatingSystem = "Linux",
                            ErrorCode = "ERR_NULL_PARAMETER"
                        }
                    }
                }
            }
        };

        var exporter = new TriageExporter();
        string json = exporter.ExportToJson(summary);
        string text = exporter.ExportToSummaryText(summary);

        Assert.Contains("cluster_001", json);
        Assert.Contains("v4.2.1.stable.official", json);

        Assert.Contains("GODOT 4 CRASH TRIAGE SUMMARY REPORT", text);
        Assert.Contains("Cluster ID  : cluster_001", text);
        Assert.Contains("HIGH [high-severity, scene-tree]", text);
    }
}
