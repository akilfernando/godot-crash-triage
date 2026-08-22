using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using GodotTriageEngine.Models;

namespace GodotTriageEngine.Services
{
    public static class CrashLogParser
    {
        private static readonly Regex FrameRegex = new Regex(
            @"at\s+(?<method>[\w\.\<\>\[\]\*\,\s]+)\s*(?:in\s+(?<file>[^:\r\n]+):line\s+(?<line>\d+))?",
            RegexOptions.Compiled | RegexOptions.IgnoreCase
        );

        public static List<NormalizedStackFrame> ParseFrames(string rawStackTrace)
        {
            var frames = new List<NormalizedStackFrame>();
            var lines = rawStackTrace.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var match = FrameRegex.Match(line);
                if (match.Success)
                {
                    string method = match.Groups["method"].Value.Trim();
                    string file = match.Groups["file"].Value.Trim();
                    int lineNum = 0;
                    if (match.Groups["line"].Success)
                    {
                        int.TryParse(match.Groups["line"].Value, out lineNum);
                    }

                    // Extract declaring type
                    string declaringType = string.Empty;
                    int lastDot = method.LastIndexOf('.');
                    if (lastDot > 0)
                    {
                        declaringType = method.Substring(0, lastDot);
                    }

                    bool isEngine = method.StartsWith("Godot.") || 
                                   method.StartsWith("System.") || 
                                   file.Contains("/godot/") || 
                                   file.Contains("servers/");

                    frames.Add(new NormalizedStackFrame
                    {
                        MethodSignature = method,
                        DeclaringType = declaringType,
                        FileName = file,
                        LineNumber = lineNum,
                        IsEngineInternal = isEngine
                    });
                }
            }

            return frames;
        }
    }
}
