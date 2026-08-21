using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using GodotCrashTriage.Core.Abstractions;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Services;

public class GodotCrashParser : ICrashParser
{
    private static readonly Regex EngineVersionRegex = new(@"Godot Engine\s+(v[^\s\[\n]+(?:\s*\[[a-f0-9]+\])?)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex OsRegex = new(@"OS:\s*(.+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex TimestampRegex = new(@"Timestamp:\s*(.+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ThreadIdRegex = new(@"Thread ID:\s*(.+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ErrorCodeRegex = new(@"Error Code:\s*(.+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex AtLocationRegex = new(@"(?:At|at):\s*(.+)", RegexOptions.Compiled);

    private static readonly Regex ErrorMessageRegex = new(@"(?:CRASH REPORT|SCRIPT ERROR|VK_ERROR_[A-Z_]+|[A-Z_]+ ERROR):\s*(.+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // Native frame: [0] SceneTree::process_nodes(double delta) at /path/to/file.cpp:412 (0x00007f8a1834f120)
    private static readonly Regex NativeFrameRegex = new(@"^\s*\[(\d+)\]\s+(.*?)\s+at\s+(.+?):(\d+)(?:\s+\((0x[0-9a-fA-F]+|\d+)\))?\s*$", RegexOptions.Compiled);

    // GDScript frame: [0] res://scripts/player/player_controller.gd:84 in function '_on_area_2d_body_entered'
    private static readonly Regex GDScriptFrameRegex = new(@"^\s*\[(\d+)\]\s+(res://.+?):(\d+)\s+in function\s+['""]?([^'""\n]+)['""]?\s*$", RegexOptions.Compiled);

    private readonly IStackNormalizer _normalizer;

    public GodotCrashParser(IStackNormalizer? normalizer = null)
    {
        _normalizer = normalizer ?? new StackNormalizer();
    }

    public CrashReport Parse(string content, string filePath)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Crash log content cannot be empty.", nameof(content));
        }

        var report = new CrashReport
        {
            SourceFilePath = filePath,
            RawContent = content,
            Metadata = new CrashMetadata()
        };

        using var reader = new StringReader(content);
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            var trimmedLine = line.Trim();

            // Metadata parsing
            if (string.IsNullOrEmpty(report.Metadata.EngineVersion))
            {
                var match = EngineVersionRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.EngineVersion = match.Groups[1].Value.Trim();
                    continue;
                }
            }

            if (string.IsNullOrEmpty(report.Metadata.OperatingSystem))
            {
                var match = OsRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.OperatingSystem = match.Groups[1].Value.Trim();
                    continue;
                }
            }

            if (!report.Metadata.Timestamp.HasValue)
            {
                var match = TimestampRegex.Match(trimmedLine);
                if (match.Success)
                {
                    var tsStr = match.Groups[1].Value.Trim();
                    if (DateTimeOffset.TryParse(tsStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedTs))
                    {
                        report.Metadata.Timestamp = parsedTs;
                    }
                    continue;
                }
            }

            if (string.IsNullOrEmpty(report.Metadata.ThreadId))
            {
                var match = ThreadIdRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.ThreadId = match.Groups[1].Value.Trim();
                    continue;
                }
            }

            if (string.IsNullOrEmpty(report.Metadata.ErrorCode))
            {
                var match = ErrorCodeRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.ErrorCode = match.Groups[1].Value.Trim();
                    continue;
                }
            }

            if (string.IsNullOrEmpty(report.Metadata.ErrorMessage))
            {
                var match = ErrorMessageRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.ErrorMessage = match.Value.Trim();
                }
            }

            if (string.IsNullOrEmpty(report.Metadata.CrashLocation))
            {
                var match = AtLocationRegex.Match(trimmedLine);
                if (match.Success)
                {
                    report.Metadata.CrashLocation = match.Groups[1].Value.Trim();
                }
            }

            // Frame parsing
            var gdMatch = GDScriptFrameRegex.Match(line);
            if (gdMatch.Success)
            {
                var frame = new StackFrame
                {
                    Index = int.Parse(gdMatch.Groups[1].Value),
                    FrameType = StackFrameType.GDScript,
                    FilePath = gdMatch.Groups[2].Value.Trim(),
                    LineNumber = int.Parse(gdMatch.Groups[3].Value),
                    Function = gdMatch.Groups[4].Value.Trim(),
                    RawFrame = line.Trim()
                };
                report.Frames.Add(frame);
                continue;
            }

            var nativeMatch = NativeFrameRegex.Match(line);
            if (nativeMatch.Success)
            {
                var frame = new StackFrame
                {
                    Index = int.Parse(nativeMatch.Groups[1].Value),
                    FrameType = StackFrameType.NativeCpp,
                    Function = nativeMatch.Groups[2].Value.Trim(),
                    FilePath = nativeMatch.Groups[3].Value.Trim(),
                    LineNumber = int.Parse(nativeMatch.Groups[4].Value),
                    Address = nativeMatch.Groups[5].Success ? nativeMatch.Groups[5].Value.Trim() : string.Empty,
                    RawFrame = line.Trim()
                };
                report.Frames.Add(frame);
                continue;
            }
        }

        if (report.Frames.Count == 0 && string.IsNullOrEmpty(report.Metadata.ErrorMessage) && string.IsNullOrEmpty(report.Metadata.EngineVersion))
        {
            throw new FormatException($"File '{filePath}' does not contain recognized Godot crash metadata or stack frames.");
        }

        report.NormalizedSignature = _normalizer.NormalizeStackSignature(report.Frames);
        report.SignatureHash = ComputeHash(report.NormalizedSignature);

        return report;
    }

    public bool TryParse(string content, string filePath, out CrashReport? report, out string? errorMessage)
    {
        try
        {
            report = Parse(content, filePath);
            errorMessage = null;
            return true;
        }
        catch (Exception ex)
        {
            report = null;
            errorMessage = ex.Message;
            return false;
        }
    }

    private static string ComputeHash(string input)
    {
        if (string.IsNullOrEmpty(input)) return "0000000000000000";
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant()[..16];
    }
}
