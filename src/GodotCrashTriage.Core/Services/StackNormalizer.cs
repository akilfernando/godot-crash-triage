using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GodotCrashTriage.Core.Abstractions;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Services;

public class StackNormalizer : IStackNormalizer
{
    // Regexes for stripping dynamic elements
    private static readonly Regex MemoryAddressRegex = new(@"0x[0-9a-fA-F]+", RegexOptions.Compiled);
    private static readonly Regex UnixPathPrefixRegex = new(@"^(/[\w.-]+)+/godot/", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex WindowsPathPrefixRegex = new(@"^[a-zA-Z]:\\([^\\]+\\)*godot\\", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex UserHomePathRegex = new(@"(/home/[^/]+|/Users/[^/]+|C:\\Users\\[^\\]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public string NormalizeFrame(StackFrame frame)
    {
        if (frame == null) return string.Empty;

        var func = frame.Function ?? string.Empty;
        var path = frame.FilePath ?? string.Empty;

        // Strip user directory prefixes
        path = UserHomePathRegex.Replace(path, "~");
        path = UnixPathPrefixRegex.Replace(path, "godot/");
        path = WindowsPathPrefixRegex.Replace(path, "godot\\");

        // Convert backslashes to forward slashes for cross-platform consistency
        path = path.Replace('\\', '/');

        // Strip memory addresses if accidentally present in function signature
        func = MemoryAddressRegex.Replace(func, "<ADDR>");

        if (frame.FrameType == StackFrameType.GDScript)
        {
            return $"GDScript:{path}:{frame.LineNumber}:{func}";
        }

        return $"Native:{func}:{path}:{frame.LineNumber}";
    }

    public string NormalizeStackSignature(IEnumerable<StackFrame> frames, int topNFrames = 5)
    {
        if (frames == null) return string.Empty;

        var selectedFrames = frames.Take(topNFrames).Select(NormalizeFrame);
        return string.Join(" | ", selectedFrames);
    }
}
