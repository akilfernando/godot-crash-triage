using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GodotTriageEngine.Models
{
    public class RawCrashLog
    {
        public string LogId { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public string ThreadId { get; set; } = string.Empty;
        public string ProcessId { get; set; } = string.Empty;
        public string ExceptionType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string RawStackTrace { get; set; } = string.Empty;
        public string GroundTruthFailureArchetype { get; set; } = string.Empty;
        public string GroundTruthCommitHash { get; set; } = string.Empty;
    }

    public class NormalizedStackFrame
    {
        public string MethodSignature { get; set; } = string.Empty;
        public string DeclaringType { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public bool IsEngineInternal { get; set; }
    }

    public class CrashCluster
    {
        [JsonPropertyName("cluster_id")]
        public string ClusterId { get; set; } = string.Empty;

        [JsonPropertyName("canonical_hash")]
        public string CanonicalHash { get; set; } = string.Empty;

        [JsonPropertyName("exception_type")]
        public string ExceptionType { get; set; } = string.Empty;

        [JsonPropertyName("archetype")]
        public string Archetype { get; set; } = string.Empty;

        [JsonPropertyName("occurrence_count")]
        public int OccurrenceCount { get; set; }

        [JsonPropertyName("sample_log_ids")]
        public List<string> SampleLogIds { get; set; } = new();

        [JsonPropertyName("normalized_stack_trace")]
        public List<string> NormalizedStackTrace { get; set; } = new();

        [JsonPropertyName("top_frame")]
        public string TopFrame { get; set; } = string.Empty;

        [JsonPropertyName("ground_truth_commit")]
        public string GroundTruthCommit { get; set; } = string.Empty;
    }

    public class SuspectCommit
    {
        [JsonPropertyName("commit_hash")]
        public string CommitHash { get; set; } = string.Empty;

        [JsonPropertyName("author")]
        public string Author { get; set; } = string.Empty;

        [JsonPropertyName("commit_message")]
        public string CommitMessage { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public string Timestamp { get; set; } = string.Empty;

        [JsonPropertyName("modified_files")]
        public List<string> ModifiedFiles { get; set; } = new();

        [JsonPropertyName("diff_summary")]
        public string DiffSummary { get; set; } = string.Empty;
    }

    public class FaultLocalizationResult
    {
        [JsonPropertyName("cluster_id")]
        public string ClusterId { get; set; } = string.Empty;

        [JsonPropertyName("exception_type")]
        public string ExceptionType { get; set; } = string.Empty;

        [JsonPropertyName("root_cause_diagnosis")]
        public string RootCauseDiagnosis { get; set; } = string.Empty;

        [JsonPropertyName("offending_source_file")]
        public string OffendingSourceFile { get; set; } = string.Empty;

        [JsonPropertyName("offending_method")]
        public string OffendingMethod { get; set; } = string.Empty;

        [JsonPropertyName("suspected_commit")]
        public SuspectCommit SuspectedCommit { get; set; } = new();

        [JsonPropertyName("localization_confidence")]
        public double LocalizationConfidence { get; set; }

        [JsonPropertyName("recommended_fix")]
        public string RecommendedFix { get; set; } = string.Empty;

        [JsonPropertyName("is_ground_truth_match")]
        public bool IsGroundTruthMatch { get; set; }
    }

    public class TriageOutputReport
    {
        [JsonPropertyName("engine_version")]
        public string EngineVersion { get; set; } = "Godot 4.3 .NET (C#) / OSSGameBench Core";

        [JsonPropertyName("analysis_timestamp")]
        public string AnalysisTimestamp { get; set; } = DateTime.UtcNow.ToString("o");

        [JsonPropertyName("total_raw_logs_processed")]
        public int TotalRawLogsProcessed { get; set; }

        [JsonPropertyName("unique_crash_clusters")]
        public int UniqueCrashClusters { get; set; }

        [JsonPropertyName("deduplication_success_rate")]
        public double DeduplicationSuccessRate { get; set; }

        [JsonPropertyName("precision_metrics")]
        public Dictionary<string, double> PrecisionMetrics { get; set; } = new();

        [JsonPropertyName("recall_metrics")]
        public Dictionary<string, double> RecallMetrics { get; set; } = new();

        [JsonPropertyName("f1_score")]
        public double F1Score { get; set; }

        [JsonPropertyName("crash_clusters")]
        public List<CrashCluster> CrashClusters { get; set; } = new();

        [JsonPropertyName("fault_localization_mapping")]
        public List<FaultLocalizationResult> FaultLocalizationMapping { get; set; } = new();
    }
}
