using System.Collections.Generic;
using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Abstractions;

public interface IStackNormalizer
{
    string NormalizeFrame(StackFrame frame);
    string NormalizeStackSignature(IEnumerable<StackFrame> frames, int topNFrames = 5);
}
