using System;

namespace GodotCrashTriage.Core.Models;

public class CrashMetadata
{
    public string EngineVersion { get; set; } = string.Empty;
    public string OperatingSystem { get; set; } = string.Empty;
    public DateTimeOffset? Timestamp { get; set; }
    public string ThreadId { get; set; } = string.Empty;
    public string ErrorCode { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string CrashLocation { get; set; } = string.Empty;
}
