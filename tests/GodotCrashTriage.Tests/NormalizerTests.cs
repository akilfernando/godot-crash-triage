using System.Collections.Generic;
using GodotCrashTriage.Core.Models;
using GodotCrashTriage.Core.Services;
using Xunit;

namespace GodotCrashTriage.Tests;

public class NormalizerTests
{
    [Fact]
    public void NormalizeFrame_StripsAddressesAndHomeDirectory()
    {
        var frame = new StackFrame
        {
            Index = 0,
            FrameType = StackFrameType.NativeCpp,
            Function = "SceneTree::process_nodes(double delta)",
            FilePath = "/home/runner/work/godot/godot/scene/main/scene_tree.cpp",
            LineNumber = 412,
            Address = "0x00007f8a1834f120"
        };

        var normalizer = new StackNormalizer();
        string normalized = normalizer.NormalizeFrame(frame);

        Assert.DoesNotContain("0x00007f8a1834f120", normalized);
        Assert.DoesNotContain("/home/runner", normalized);
        Assert.Contains("SceneTree::process_nodes(double delta)", normalized);
        Assert.Contains("scene/main/scene_tree.cpp:412", normalized);
    }

    [Fact]
    public void NormalizeStackSignature_LimitsToTopNFrames()
    {
        var frames = new List<StackFrame>();
        for (int i = 0; i < 10; i++)
        {
            frames.Add(new StackFrame
            {
                Index = i,
                FrameType = StackFrameType.NativeCpp,
                Function = $"Func_{i}",
                FilePath = $"/src/file_{i}.cpp",
                LineNumber = i * 10
            });
        }

        var normalizer = new StackNormalizer();
        string sig = normalizer.NormalizeStackSignature(frames, topNFrames: 3);

        Assert.Contains("Func_0", sig);
        Assert.Contains("Func_1", sig);
        Assert.Contains("Func_2", sig);
        Assert.DoesNotContain("Func_3", sig);
    }
}
