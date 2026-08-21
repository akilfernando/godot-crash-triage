using System.Collections.Generic;

namespace GodotCrashTriage.Core.Models;

public class CrashReport
{
    public string SourceFilePath { get; set; } = string.Empty;
    public CrashMetadata Metadata { get; set; } = new();
    public List<StackFrame> Frames { get; set; } = new();
    public string NormalizedSignature { get; set; } = string.Empty;
    public string SignatureHash { get; set; } = string.Empty;
    public string RawContent { get; set; } = string.Empty;
}
