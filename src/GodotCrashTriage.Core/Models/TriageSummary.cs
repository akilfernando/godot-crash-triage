using System;
using System.Collections.Generic;

namespace GodotCrashTriage.Core.Models;

public class TriageSummary
{
    public int TotalFilesProcessed { get; set; }
    public int ValidCrashReports { get; set; }
    public int InvalidFilesCount { get; set; }
    public List<string> InvalidFiles { get; set; } = new();
    public int TotalClusters { get; set; }
    public List<CrashCluster> Clusters { get; set; } = new();
    public DateTimeOffset ProcessingTime { get; set; } = DateTimeOffset.UtcNow;
}
