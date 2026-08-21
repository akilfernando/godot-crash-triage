using System;
using System.Collections.Generic;
using System.Linq;
using GodotCrashTriage.Core.Abstractions;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Services;

public class CrashClusterer : ICrashClusterer
{
    private readonly int _topNFrames;

    public CrashClusterer(int topNFrames = 5)
    {
        _topNFrames = topNFrames;
    }

    public List<CrashCluster> Cluster(IEnumerable<CrashReport> reports, double similarityThreshold = 0.7)
    {
        if (reports == null) return new List<CrashCluster>();

        var reportList = reports.ToList();
        if (reportList.Count == 0) return new List<CrashCluster>();

        var clusters = new List<CrashCluster>();

        foreach (var report in reportList)
        {
            CrashCluster? bestCluster = null;
            double maxSimilarity = -1.0;

            foreach (var cluster in clusters)
            {
                // Fast path: Exact top-N frame signature hash match
                if (!string.IsNullOrEmpty(report.SignatureHash) &&
                    report.SignatureHash.Equals(cluster.RepresentativeCrash.SignatureHash, StringComparison.OrdinalIgnoreCase))
                {
                    bestCluster = cluster;
                    maxSimilarity = 1.0;
                    break;
                }

                // Distance fallback: Levenshtein & Token distance on normalized signature
                double sim = CalculateSimilarity(report.NormalizedSignature, cluster.RepresentativeCrash.NormalizedSignature);
                if (sim >= similarityThreshold && sim > maxSimilarity)
                {
                    maxSimilarity = sim;
                    bestCluster = cluster;
                }
            }

            if (bestCluster != null)
            {
                bestCluster.Reports.Add(report);
                bestCluster.Count = bestCluster.Reports.Count;
            }
            else
            {
                var newCluster = new CrashCluster
                {
                    ClusterId = $"cluster_{clusters.Count + 1:D3}",
                    RepresentativeCrash = report,
                    Count = 1,
                    Reports = new List<CrashReport> { report }
                };
                clusters.Add(newCluster);
            }
        }

        // Finalize cluster properties (IDs, Severity, Tags, Averages)
        for (int i = 0; i < clusters.Count; i++)
        {
            var cluster = clusters[i];
            cluster.ClusterId = $"cluster_{i + 1:D3}";
            cluster.AverageSimilarity = CalculateAverageClusterSimilarity(cluster);
            AssignSeverityAndTags(cluster);
        }

        return clusters.OrderByDescending(c => c.Count).ToList();
    }

    public static double CalculateSimilarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 1.0;
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0.0;
        if (s1.Equals(s2, StringComparison.OrdinalIgnoreCase)) return 1.0;

        double levSim = CalculateLevenshteinSimilarity(s1, s2);
        double tokenSim = CalculateTokenJaccardSimilarity(s1, s2);

        return Math.Max(levSim, tokenSim);
    }

    public static double CalculateLevenshteinSimilarity(string s1, string s2)
    {
        int dist = LevenshteinDistance(s1, s2);
        int maxLen = Math.Max(s1.Length, s2.Length);
        if (maxLen == 0) return 1.0;
        return 1.0 - ((double)dist / maxLen);
    }

    public static int LevenshteinDistance(string s1, string s2)
    {
        if (s1 == s2) return 0;
        if (s1.Length == 0) return s2.Length;
        if (s2.Length == 0) return s1.Length;

        int[,] d = new int[s1.Length + 1, s2.Length + 1];

        for (int i = 0; i <= s1.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= s2.Length; j++) d[0, j] = j;

        for (int i = 1; i <= s1.Length; i++)
        {
            for (int j = 1; j <= s2.Length; j++)
            {
                int cost = (s1[i - 1] == s2[j - 1]) ? 0 : 1;
                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[s1.Length, s2.Length];
    }

    public static double CalculateTokenJaccardSimilarity(string s1, string s2)
    {
        var delimiters = new[] { ' ', '|', ':', '/', '\\', '.', '(', ')', '[', ']', ',', '-' };
        var set1 = new HashSet<string>(s1.Split(delimiters, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
        var set2 = new HashSet<string>(s2.Split(delimiters, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

        if (set1.Count == 0 && set2.Count == 0) return 1.0;
        if (set1.Count == 0 || set2.Count == 0) return 0.0;

        int intersection = set1.Count(t => set2.Contains(t));
        int union = set1.Union(set2, StringComparer.OrdinalIgnoreCase).Count();

        return (double)intersection / union;
    }

    private static double CalculateAverageClusterSimilarity(CrashCluster cluster)
    {
        if (cluster.Reports.Count <= 1) return 1.0;

        double sum = 0;
        int count = 0;
        var repSig = cluster.RepresentativeCrash.NormalizedSignature;

        foreach (var report in cluster.Reports)
        {
            sum += CalculateSimilarity(repSig, report.NormalizedSignature);
            count++;
        }

        return count > 0 ? sum / count : 1.0;
    }

    private static void AssignSeverityAndTags(CrashCluster cluster)
    {
        var rep = cluster.RepresentativeCrash;
        var tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var errCode = rep.Metadata.ErrorCode ?? string.Empty;
        var errMsg = rep.Metadata.ErrorMessage ?? string.Empty;
        var raw = rep.RawContent ?? string.Empty;

        SeverityLevel severity = SeverityLevel.Medium;

        // Determine severity & tags
        if (raw.Contains("SIGSEGV", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("VK_ERROR_DEVICE_LOST", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("ERR_OUT_OF_MEMORY", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("deadlock", StringComparison.OrdinalIgnoreCase) ||
            raw.Contains("panic", StringComparison.OrdinalIgnoreCase))
        {
            severity = SeverityLevel.Critical;
            tags.Add("critical-severity");
        }
        else if (raw.Contains("Null instance dereference", StringComparison.OrdinalIgnoreCase) ||
                 raw.Contains("ERR_NULL_PARAMETER", StringComparison.OrdinalIgnoreCase) ||
                 raw.Contains("ERR_CANT_CREATE", StringComparison.OrdinalIgnoreCase) ||
                 raw.Contains("ERR_BUSY", StringComparison.OrdinalIgnoreCase))
        {
            severity = SeverityLevel.High;
            tags.Add("high-severity");
        }
        else if (raw.Contains("SCRIPT ERROR", StringComparison.OrdinalIgnoreCase) ||
                 raw.Contains("ERR_SCRIPT_FAILED", StringComparison.OrdinalIgnoreCase))
        {
            severity = SeverityLevel.Medium;
            tags.Add("medium-severity");
        }
        else
        {
            severity = SeverityLevel.Low;
            tags.Add("low-severity");
        }

        // Domain specific tags
        if (raw.Contains("GDScript", StringComparison.OrdinalIgnoreCase) || rep.Frames.Any(f => f.FrameType == StackFrameType.GDScript))
        {
            tags.Add("gdscript-vm");
        }
        if (raw.Contains("Vulkan", StringComparison.OrdinalIgnoreCase) || raw.Contains("RenderingDevice", StringComparison.OrdinalIgnoreCase))
        {
            tags.Add("rendering-vulkan");
        }
        if (raw.Contains("Physics", StringComparison.OrdinalIgnoreCase))
        {
            tags.Add("physics-3d");
        }
        if (raw.Contains("Audio", StringComparison.OrdinalIgnoreCase) || raw.Contains("CoreAudio", StringComparison.OrdinalIgnoreCase))
        {
            tags.Add("audio-driver");
        }
        if (raw.Contains("SceneTree", StringComparison.OrdinalIgnoreCase))
        {
            tags.Add("scene-tree");
        }

        cluster.Severity = severity;
        cluster.SeverityTags = tags.ToList();

        var topFrame = rep.Frames.FirstOrDefault();
        if (topFrame != null)
        {
            cluster.PrimaryTitle = $"{rep.Metadata.ErrorMessage ?? "Crash"} in {topFrame.Function}";
        }
        else if (!string.IsNullOrEmpty(rep.Metadata.ErrorMessage))
        {
            cluster.PrimaryTitle = rep.Metadata.ErrorMessage;
        }
        else
        {
            cluster.PrimaryTitle = "Unclassified Godot Crash";
        }
    }
}
