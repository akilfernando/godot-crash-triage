using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GodotTriageEngine.Models;
using GodotTriageEngine.Services;

namespace GodotTriageEngine
{
    internal class Program
    {
        private const string OutputJsonFile = "triage_engine_results.json";

        static void Main(string[] args)
        {
            Console.WriteLine("===========================================================================");
            Console.WriteLine("       GODOT 4 C# CRASH LOG TRIAGE PROTOTYPE");
            Console.WriteLine("   Memory-Independent Stack Normalization & Heuristic Fault Localization");
            Console.WriteLine("===========================================================================\n");

            // 1. Ingestion: Generate / Ingest Synthetic Godot 4 C# Crash Logs
            Console.WriteLine("[Step 1/4] Ingesting synthetic Godot 4 C# crash logs (6 simulated failure patterns)...");
            var rawLogs = SyntheticLogGenerator.GenerateSyntheticLogs(50);
            Console.WriteLine($" -> Ingested {rawLogs.Count} synthetic crash logs with dynamic memory addresses and timestamps.\n");

            // 2. Deduplication: Memory-Independent Normalization and Hashing
            Console.WriteLine("[Step 2/4] Executing memory-independent stack frame normalization & SHA-256 deduplication...");
            var clusters = DeduplicationEngine.ClusterCrashLogs(rawLogs);
            
            double dedupRate = ((double)(rawLogs.Count - clusters.Count) / rawLogs.Count) * 100.0;
            Console.WriteLine($" -> Formed {clusters.Count} unique crash clusters from {rawLogs.Count} raw logs.");
            Console.WriteLine($" -> Deduplication Rate: {dedupRate:F1}%\n");

            // 3. Fault Localization: Rule-Based Heuristic Triage & Suspect Commit Mapping
            Console.WriteLine("[Step 3/4] Running heuristic fault localization & Git commit mapping on synthetic testbed...");
            var repositoryCommits = SyntheticLogGenerator.GetProjectRepositoryCommits();
            var localizer = new HeuristicFaultLocalizer(repositoryCommits);

            var localizationResults = new List<FaultLocalizationResult>();
            int correctMatches = 0;

            foreach (var cluster in clusters)
            {
                var result = localizer.LocalizeCrashCluster(cluster);
                localizationResults.Add(result);

                if (result.IsGroundTruthMatch)
                {
                    correctMatches++;
                }

                Console.WriteLine($"   * [{cluster.ClusterId}] {cluster.Archetype}");
                Console.WriteLine($"     - Exception  : {cluster.ExceptionType}");
                Console.WriteLine($"     - Occurrences: {cluster.OccurrenceCount} logs ({cluster.OccurrenceCount * 100.0 / rawLogs.Count:F1}%)");
                Console.WriteLine($"     - Suspect Commit: {result.SuspectedCommit.CommitHash.Substring(0, 10)}... (\"{result.SuspectedCommit.CommitMessage}\")");
                Console.WriteLine($"     - File & Method : {result.OffendingSourceFile} -> {result.OffendingMethod}");
                Console.WriteLine($"     - Root Cause    : {result.RootCauseDiagnosis.Substring(0, Math.Min(85, result.RootCauseDiagnosis.Length))}...");
                Console.WriteLine();
            }

            // 4. Build and Export Structured JSON Artifact
            Console.WriteLine("[Step 4/4] Exporting structured triage results to JSON artifact...");
            var outputReport = new TriageOutputReport
            {
                EngineVersion = "Godot 4.3 .NET C# (Synthetic Failure Testbed)",
                AnalysisTimestamp = DateTime.UtcNow.ToString("o"),
                TotalRawLogsProcessed = rawLogs.Count,
                UniqueCrashClusters = clusters.Count,
                DeduplicationSuccessRate = Math.Round(dedupRate, 2),
                EvaluationNotes = $"Evaluated on synthetic testbed of {rawLogs.Count} logs across {clusters.Count} failure archetypes.",
                CrashClusters = clusters,
                FaultLocalizationMapping = localizationResults
            };

            string jsonOutput = JsonSerializer.Serialize(outputReport, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            string outputPath = Path.GetFullPath(OutputJsonFile);
            File.WriteAllText(outputPath, jsonOutput);
            Console.WriteLine($" -> Structured triage results saved to: '{outputPath}'\n");

            // Terminal Summary
            Console.WriteLine("===========================================================================");
            Console.WriteLine("               TRIAGE PROTOTYPE EXECUTION COMPLETE");
            Console.WriteLine("===========================================================================");
            Console.WriteLine($" Total Synthetic Logs Processed  : {rawLogs.Count}");
            Console.WriteLine($" Unique Crash Clusters Isolated  : {clusters.Count}");
            Console.WriteLine($" Deduplication Success Rate      : {dedupRate:F1}%");
            Console.WriteLine($" Heuristic Cluster Match         : {correctMatches}/{clusters.Count} testbed clusters mapped");
            Console.WriteLine($" Generated Output Artifact       : {outputPath}");
            Console.WriteLine("===========================================================================\n");
        }
    }
}
