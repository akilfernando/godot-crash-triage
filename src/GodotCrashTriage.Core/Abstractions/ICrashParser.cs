using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Abstractions;

public interface ICrashParser
{
    CrashReport Parse(string content, string filePath);
    bool TryParse(string content, string filePath, out CrashReport? report, out string? errorMessage);
}
