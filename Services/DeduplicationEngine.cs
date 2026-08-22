using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using GodotTriageEngine.Models;

namespace GodotTriageEngine.Services
{
    public static class DeduplicationEngine
    {
        // Regex patterns for memory addresses, pointers, and dynamic run state
        private static readonly Regex HexAddressRegex = new Regex(@"0x[0-9a-fA-F]{4,16}", RegexOptions.Compiled);
        private static readonly Regex PtrAddressRegex = new Regex(@"\[ptr:0x[0-9a-fA-F]+\]", RegexOptions.Compiled);
        private static readonly Regex OffsetRegex = new Regex(@"\+\s*0x[0-9a-fA-F]+", RegexOptions.Compiled);
        private static readonly Regex TimestampRegex = new Regex(@"\[\d{4}-\d{2}-\d{2}\s+\d{2}:\d{2}:\d{2}(?:\.\d+)?\]", RegexOptions.Compiled);
        private static readonly Regex PidTidRegex = new Regex(@"\[(?:PID|TID)\s+[^\]]+\]", RegexOptions.Compiled);
        private static readonly Regex FilePathDriveRegex = new Regex(@"[A-Za-z]:\\[^\\]+\\", RegexOptions.Compiled);

        /// <summary>
        /// Normalizes raw stack trace text by stripping memory addresses, pointers, timestamps,
        /// and local directory paths to produce a canonical invariant representation.
        /// </summary>
        public static string NormalizeStackTrace(string rawStackTrace)
        {
            if (string.IsNullOrWhiteSpace(rawStackTrace))
                return string.Empty;

            var lines = rawStackTrace.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            var normalizedLines = new List<string>();

            foreach (var line in lines)
            {
                string clean = line.Trim();

                // Skip header banner lines with PID/TID/timestamps
                if (clean.StartsWith("[Godot Engine") || clean.StartsWith("ERROR:") || clean.StartsWith("CRASH:") || clean.StartsWith("FATAL:"))
                {
                    // Keep exception type and message outline, strip dynamic values
                    clean = TimestampRegex.Replace(clean, string.Empty);
                    clean = PidTidRegex.Replace(clean, string.Empty);
                    clean = HexAddressRegex.Replace(clean, string.Empty);
                }

                // Strip dynamic memory addresses and pointer tags
                clean = PtrAddressRegex.Replace(clean, string.Empty);
                clean = HexAddressRegex.Replace(clean, string.Empty);
                clean = OffsetRegex.Replace(clean, string.Empty);

                // Normalize Windows vs Unix file separators
                clean = clean.Replace('\\', '/');
                clean = FilePathDriveRegex.Replace(clean, string.Empty);

                // Strip extra spaces and bracket artifacts
                clean = clean.Replace("[]", string.Empty);
                clean = Regex.Replace(clean, @"\s+", " ").Trim();

                if (!string.IsNullOrWhiteSpace(clean))
                {
                    normalizedLines.Add(clean);
                }
            }

            return string.Join("\n", normalizedLines);
        }

        /// <summary>
        /// Computes a deterministic SHA-256 canonical hash of the normalized stack trace.
        /// </summary>
        public static string ComputeCanonicalHash(string normalizedStackTrace)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(normalizedStackTrace));
            var sb = new StringBuilder();
            for (int i = 0; i < 8; i++) // 16-character hex hash
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }

        /// <summary>
        /// Groups raw crash logs into distinct unique crash clusters based on canonical memory-independent hashes.
        /// </summary>
        public static List<CrashCluster> ClusterCrashLogs(List<RawCrashLog> rawLogs)
        {
            var clusterMap = new Dictionary<string, CrashCluster>();

            foreach (var log in rawLogs)
            {
                string normalized = NormalizeStackTrace(log.RawStackTrace);
                string hash = ComputeCanonicalHash(normalized);

                if (!clusterMap.TryGetValue(hash, out var cluster))
                {
                    var frames = CrashLogParser.ParseFrames(log.RawStackTrace);
                    string topFrame = frames.Count > 0 ? frames[0].MethodSignature : "Unknown";

                    cluster = new CrashCluster
                    {
                        ClusterId = $"CLUSTER_{clusterMap.Count + 1:D2}",
                        CanonicalHash = hash,
                        ExceptionType = log.ExceptionType,
                        Archetype = log.GroundTruthFailureArchetype,
                        OccurrenceCount = 0,
                        NormalizedStackTrace = new List<string>(normalized.Split('\n')),
                        TopFrame = topFrame,
                        GroundTruthCommit = log.GroundTruthCommitHash
                    };
                    clusterMap[hash] = cluster;
                }

                cluster.OccurrenceCount++;
                if (cluster.SampleLogIds.Count < 5)
                {
                    cluster.SampleLogIds.Add(log.LogId);
                }
            }

            return new List<CrashCluster>(clusterMap.Values);
        }
    }
}
