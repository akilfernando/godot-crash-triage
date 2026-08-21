using System;
using GodotCrashTriage.Core.Models;
using GodotCrashTriage.Core.Services;
using Xunit;

namespace GodotCrashTriage.Tests;

public class ParserTests
{
    [Fact]
    public void Parse_NativeCppCrash_ExtractsMetadataAndFrames()
    {
        string logContent = @"Godot Engine v4.2.1.stable.official [d48bda40f]
OS: Linux 6.5.0-28-generic (Ubuntu 22.04 LTS) - X11 - Vulkan 1.3.239
Timestamp: 2024-05-10T14:22:01Z
Thread ID: 0x7f8a12bc0700
Error Code: ERR_NULL_PARAMETER (0x80000003)

CRASH REPORT: Null instance dereference in SceneTree node processing.
===================================================================
At: doc/src/scene/main/scene_tree.cpp:412: process_nodes()
Stack Trace:
  [0] SceneTree::process_nodes(double delta) at /home/runner/work/godot/godot/scene/main/scene_tree.cpp:412 (0x00007f8a1834f120)
  [1] SceneTree::iteration(double delta) at /home/runner/work/godot/godot/scene/main/scene_tree.cpp:520 (0x00007f8a1834f890)";

        var parser = new GodotCrashParser();
        var report = parser.Parse(logContent, "test_native.log");

        Assert.NotNull(report);
        Assert.Equal("v4.2.1.stable.official [d48bda40f]", report.Metadata.EngineVersion);
        Assert.Equal("Linux 6.5.0-28-generic (Ubuntu 22.04 LTS) - X11 - Vulkan 1.3.239", report.Metadata.OperatingSystem);
        Assert.Equal("0x7f8a12bc0700", report.Metadata.ThreadId);
        Assert.Equal("ERR_NULL_PARAMETER (0x80000003)", report.Metadata.ErrorCode);
        Assert.Equal(2, report.Frames.Count);

        Assert.Equal(StackFrameType.NativeCpp, report.Frames[0].FrameType);
        Assert.Equal("SceneTree::process_nodes(double delta)", report.Frames[0].Function);
        Assert.Equal(412, report.Frames[0].LineNumber);
        Assert.Equal("0x00007f8a1834f120", report.Frames[0].Address);
    }

    [Fact]
    public void Parse_GDScriptError_ExtractsGDScriptFrames()
    {
        string logContent = @"Godot Engine v4.2.2.stable.official [1507d4241]
OS: Windows 11 (build 22631) - Vulkan 1.3.260
Timestamp: 2024-05-11T09:15:30Z
Thread ID: 4102
Error Code: ERR_SCRIPT_FAILED (0x80000010)

SCRIPT ERROR: Invalid get index 'health' (on base: 'null instance').
          at: _on_area_2d_body_entered (res://scripts/player/player_controller.gd:84)
GDScript Stack Trace:
  [0] res://scripts/player/player_controller.gd:84 in function '_on_area_2d_body_entered'
  [1] res://scripts/enemies/boss_ai.gd:142 in function 'apply_damage'";

        var parser = new GodotCrashParser();
        var report = parser.Parse(logContent, "test_gdscript.log");

        Assert.NotNull(report);
        Assert.Equal("ERR_SCRIPT_FAILED (0x80000010)", report.Metadata.ErrorCode);
        Assert.Equal(2, report.Frames.Count);

        Assert.Equal(StackFrameType.GDScript, report.Frames[0].FrameType);
        Assert.Equal("_on_area_2d_body_entered", report.Frames[0].Function);
        Assert.Equal("res://scripts/player/player_controller.gd", report.Frames[0].FilePath);
        Assert.Equal(84, report.Frames[0].LineNumber);
    }

    [Fact]
    public void TryParse_InvalidContent_ReturnsFalse()
    {
        string invalidContent = "This is random log data with no godot crash content.";
        var parser = new GodotCrashParser();

        bool success = parser.TryParse(invalidContent, "invalid.log", out var report, out var errMsg);

        Assert.False(success);
        Assert.Null(report);
        Assert.NotNull(errMsg);
    }
}
