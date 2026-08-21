namespace GodotCrashTriage.Core.Models;

public class StackFrame
{
    public int Index { get; set; }
    public StackFrameType FrameType { get; set; } = StackFrameType.Unknown;
    public string Function { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int LineNumber { get; set; }
    public string Address { get; set; } = string.Empty;
    public string RawFrame { get; set; } = string.Empty;

    public override string ToString()
    {
        return $"[{Index}] {Function} at {FilePath}:{LineNumber}";
    }
}
