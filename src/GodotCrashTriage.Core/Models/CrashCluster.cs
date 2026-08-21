using System.Collections.Generic;

namespace GodotCrashTriage.Core.Models;

public class CrashCluster
{
    public string ClusterId { get; set; } = string.Empty;
    public SeverityLevel Severity { get; set; } = SeverityLevel.Medium;
    public List<string> SeverityTags { get; set; } = new();
    public string PrimaryTitle { get; set; } = string.Empty;
    public int Count { get; set; }
    public double AverageSimilarity { get; set; }
    public CrashReport RepresentativeCrash { get; set; } = new();
    public List<CrashReport> Reports { get; set; } = new();
}
