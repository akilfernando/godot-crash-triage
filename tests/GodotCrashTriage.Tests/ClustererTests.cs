using System.Collections.Generic;
using GodotCrashTriage.Core.Models;
using GodotCrashTriage.Core.Services;
using Xunit;

namespace GodotCrashTriage.Tests;

public class ClustererTests
{
    [Fact]
    public void LevenshteinAndTokenSimilarity_ExactMatch_ReturnsOne()
    {
        string sig = "Native:SceneTree::process_nodes(double delta):scene/main/scene_tree.cpp:412";
        double sim = CrashClusterer.CalculateSimilarity(sig, sig);
        Assert.Equal(1.0, sim);
    }

    [Fact]
    public void Cluster_SimilarReports_GroupedIntoSameCluster()
    {
        var normalizer = new StackNormalizer();
        var parser = new GodotCrashParser(normalizer);

        string log1 = @"Godot Engine v4.2.1.stable.official [d48bda40f]
OS: Linux 6.5.0-28-generic - Vulkan 1.3.239
Error Code: ERR_NULL_PARAMETER (0x80000003)
CRASH REPORT: Null instance dereference in SceneTree
Stack Trace:
  [0] SceneTree::process_nodes(double delta) at /home/runner/work/godot/godot/scene/main/scene_tree.cpp:412 (0x00007f8a1834f120)
  [1] SceneTree::iteration(double delta) at /home/runner/work/godot/godot/scene/main/scene_tree.cpp:520 (0x00007f8a1834f890)";

        string log2 = @"Godot Engine v4.2.1.stable.official [d48bda40f]
OS: Windows 11 - Vulkan 1.3.260
Error Code: ERR_NULL_PARAMETER (0x80000003)
CRASH REPORT: Null instance dereference in SceneTree
Stack Trace:
  [0] SceneTree::process_nodes(double delta) at C:\Users\builder\godot\scene\main\scene_tree.cpp:412 (0x00007ff6a2a11048)
  [1] SceneTree::iteration(double delta) at C:\Users\builder\godot\scene\main\scene_tree.cpp:520 (0x00007ff6a2b84290)";

        var report1 = parser.Parse(log1, "log1.log");
        var report2 = parser.Parse(log2, "log2.log");

        var clusterer = new CrashClusterer();
        var clusters = clusterer.Cluster(new[] { report1, report2 }, similarityThreshold: 0.7);

        Assert.Single(clusters);
        Assert.Equal(2, clusters[0].Count);
        Assert.Equal(SeverityLevel.High, clusters[0].Severity);
    }
}
