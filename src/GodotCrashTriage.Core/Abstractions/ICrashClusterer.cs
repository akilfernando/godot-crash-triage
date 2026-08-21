using System.Collections.Generic;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Abstractions;

public interface ICrashClusterer
{
    List<CrashCluster> Cluster(IEnumerable<CrashReport> reports, double similarityThreshold = 0.7);
}
