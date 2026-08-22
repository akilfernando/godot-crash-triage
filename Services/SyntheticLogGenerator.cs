using System;
using System.Collections.Generic;
using GodotTriageEngine.Models;

namespace GodotTriageEngine.Services
{
    /// <summary>
    /// Generates synthetic Godot 4 C# crash logs modeling 6 common game engine failure patterns:
    /// 1. NodePath resolution failure after SceneTree reparenting
    /// 2. Null PhysicsDirectBodyState3D reference in _PhysicsProcess
    /// 3. Shader UniformSet layout descriptor binding mismatch
    /// 4. Multi-threaded RenderingServer race condition during SceneTree transition
    /// 5. Signal emission to disposed UI Callable target
    /// 6. NavigationAgent3D empty path waypoint index overflow
    /// </summary>
    public static class SyntheticLogGenerator
    {
        private static readonly Random Rng = new Random(42);

        public static List<RawCrashLog> GenerateSyntheticLogs(int count = 50)
        {
            var logs = new List<RawCrashLog>();

            var archetypes = new[]
            {
                // Archetype 1: NodePath resolution failure (Scene reparenting)
                new {
                    Name = "NodePath Resolution Failure (Scene Reparenting)",
                    CommitHash = "a3f89b1c7d2e4f5061728394a5b6c7d8e9f01234",
                    Exception = "System.NullReferenceException",
                    Message = "Object reference not set to an instance of an object at Node.GetNode<T>()",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ff700000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ff700000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x1f0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
ERROR: Script Error: System.NullReferenceException: NodePath not found: '/root/World/Level_01/Player/WeaponHolder'
   at Godot.Node.GetNode[T](NodePath path) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/Node.cs:line 742 [0x{addr1:x16}]
   at Game.Core.Combat.WeaponController._Ready() in C:\GameProject\Source\Combat\WeaponController.cs:line 58 [0x{addr2:x16}]
   at Godot.NativeInterop.NativeFuncs.godotsharp_method_bind_ptrcall(IntPtr method, IntPtr instance, IntPtr* args, IntPtr ret) [ptr:0x{ptr:x16}]
   at Godot.Node._Notification(Int32 what) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/Node.cs:line 1205";
                    })
                },

                // Archetype 2: Null Physics Direct Body State Reference
                new {
                    Name = "Null PhysicsDirectBodyState3D Reference in _PhysicsProcess",
                    CommitHash = "c4d7e2a9b8f1035768249153b6c7d8e9f0a1b2c3",
                    Exception = "System.NullReferenceException",
                    Message = "PhysicsDirectBodyState3D was null during Kinematic Collision resolution",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ff800000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ff800000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x2a0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
CRASH: System.NullReferenceException: Object reference not set to an instance of an object.
   at Game.Core.Physics.PlayerCharacter3D._PhysicsProcess(Double delta) in C:\GameProject\Source\Physics\PlayerCharacter3D.cs:line 142 [0x{addr1:x16}]
   at Godot.KinematicCollision3D.GetCollider() in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Generated/GodotObjects/KinematicCollision3D.cs:line 88 [0x{addr2:x16}]
   at Godot.NativeInterop.NativeFuncs.godotsharp_internal_physics_step(IntPtr bodyState, Double delta) [ptr:0x{ptr:x16}]
   at Godot.PhysicsServer3D.Step(Double step) in /root/godot/servers/physics_3d/godot_physics_server_3d.cpp:line 320";
                    })
                },

                // Archetype 3: Shader Uniform Buffer Binding Mismatch
                new {
                    Name = "Shader Uniform Buffer Layout Binding Mismatch",
                    CommitHash = "f9a8b7c6d5e4f32109876543210fedcba9876543",
                    Exception = "Godot.EngineException",
                    Message = "RenderingDevice: Uniform set mismatch at binding index 2",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ff900000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ff900000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x3b0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
ERROR: RenderingServer: UniformSet creation failed: Uniform at binding 2 type does not match shader descriptor.
   at Godot.RenderingServer.UniformSetCreate(Rid uniformSet, Array uniforms, Rid shader, Int32 shaderSet) in /root/godot/servers/rendering/rendering_server_default.cpp:line 1845 [0x{addr1:x16}]
   at Game.Rendering.CustomPostProcessPipeline.CreateComputePipeline() in C:\GameProject\Source\Rendering\CustomPostProcessPipeline.cs:line 94 [0x{addr2:x16}]
   at Game.Rendering.PostProcessManager.Initialize(RenderingDevice rd) in C:\GameProject\Source\Rendering\PostProcessManager.cs:line 45 [ptr:0x{ptr:x16}]
   at Godot.SubViewport._Draw() in /root/godot/scene/main/viewport.cpp:line 412";
                    })
                },

                // Archetype 4: Multi-threaded RenderingServer Race Condition
                new {
                    Name = "Multi-Threaded RenderingServer Race Condition on Scene Unload",
                    CommitHash = "e1f2a3b4c5d6e7f809182736455463728190a1b2",
                    Exception = "System.ObjectDisposedException",
                    Message = "Cannot access a disposed Godot Object during background render pass",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ffa00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ffa00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x4c0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
FATAL: System.ObjectDisposedException: Cannot access a disposed Godot Object. Object name: 'TerrainMeshInstance3D'.
   at Godot.NativeInterop.NativeFuncs.godotsharp_ref_get_object(IntPtr ptr) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/NativeInterop/NativeFuncs.cs:line 310 [0x{addr1:x16}]
   at Game.World.ChunkRenderer.AsyncMeshUpdateWorker() in C:\GameProject\Source\World\ChunkRenderer.cs:line 215 [0x{addr2:x16}]
   at System.Threading.Tasks.Task.Execute() [ptr:0x{ptr:x16}]
   at System.Threading.ThreadPoolWorkQueue.Dispatch()";
                    })
                },

                // Archetype 5: Signal Connection to Disposed Object
                new {
                    Name = "Signal Emission to Disposed UI Callable Target",
                    CommitHash = "b2c3d4e5f6a7b8c90123456789abcdef01234567",
                    Exception = "Godot.SignalException",
                    Message = "Error calling from signal 'HealthChanged' to callable: Instance is invalid or disposed",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ffb00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ffb00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x5d0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
ERROR: Error calling from signal 'HealthChanged' to callable: Callable::call failed. Object instance was already queued for deletion.
   at Godot.GodotObject.EmitSignal(StringName signal, Variant[] args) in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Core/GodotObject.cs:line 412 [0x{addr1:x16}]
   at Game.Gameplay.HealthComponent.ApplyDamage(Single amount) in C:\GameProject\Source\Gameplay\HealthComponent.cs:line 82 [0x{addr2:x16}]
   at Game.Gameplay.DamageTrigger._OnBodyEntered(Node3D body) in C:\GameProject\Source\Gameplay\DamageTrigger.cs:line 34 [ptr:0x{ptr:x16}]
   at Godot.Area3D._OnBodyEntered(Rid bodyRid, Node3D body, Int32 bodyShapeIndex, Int32 localShapeIndex)";
                    })
                },

                // Archetype 6: NavigationAgent3D Waypoint Index Out of Bounds
                new {
                    Name = "NavigationAgent3D Empty Path Waypoint Index Overflow",
                    CommitHash = "d8e9f01a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d7e",
                    Exception = "System.IndexOutOfRangeException",
                    Message = "NavigationAgent3D.GetCurrentNavigationPath(): Index was outside the bounds of the array",
                    GenerateStack = (Func<string>)(() => {
                        ulong addr1 = (ulong)(0x7ffc00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong addr2 = (ulong)(0x7ffc00000000 + Rng.Next(0x1000, 0xfffffff));
                        ulong ptr = (ulong)(0x6e0000000000 + Rng.Next(0x1000, 0xfffffff));
                        int tid = Rng.Next(1000, 9999);
                        string ts = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 5000)).ToString("yyyy-MM-dd HH:mm:ss.fff");

                        return $@"[Godot Engine 4.3.stable.mono.official] [PID {Rng.Next(10000, 60000)}] [TID {tid}] [{ts}]
CRASH: System.IndexOutOfRangeException: Index was outside the bounds of the array during NavigationMesh recalculation.
   at Game.AI.EnemyNavigationController.GetNextSteeringVector() in C:\GameProject\Source\AI\EnemyNavigationController.cs:line 118 [0x{addr1:x16}]
   at Game.AI.EnemyNavigationController._PhysicsProcess(Double delta) in C:\GameProject\Source\AI\EnemyNavigationController.cs:line 64 [0x{addr2:x16}]
   at Godot.NavigationAgent3D.GetNextPathPosition() in /root/godot/modules/mono/glue/GodotSharp/GodotSharp/Generated/GodotObjects/NavigationAgent3D.cs:line 204 [ptr:0x{ptr:x16}]
   at Godot.NavigationServer3D.MapGetPath(Rid map, Vector3 origin, Vector3 destination, Boolean optimize) in /root/godot/servers/navigation/navigation_server_3d.cpp:line 512";
                    })
                }
            };

            // Distribute 50 logs across the 6 archetypes (approx 8-9 logs per cluster)
            for (int i = 0; i < count; i++)
            {
                var archetype = archetypes[i % archetypes.Length];
                string rawStack = archetype.GenerateStack();

                logs.Add(new RawCrashLog
                {
                    LogId = $"LOG_{i + 1:D3}",
                    Timestamp = DateTime.UtcNow.AddMinutes(-Rng.Next(1, 10000)).ToString("yyyy-MM-dd HH:mm:ss.fff"),
                    ThreadId = $"0x{Rng.Next(0x1000, 0xffff):x4}",
                    ProcessId = Rng.Next(10000, 60000).ToString(),
                    ExceptionType = archetype.Exception,
                    Message = archetype.Message,
                    RawStackTrace = rawStack,
                    GroundTruthFailureArchetype = archetype.Name,
                    GroundTruthCommitHash = archetype.CommitHash
                });
            }

            return logs;
        }

        public static List<SuspectCommit> GetProjectRepositoryCommits()
        {
            return new List<SuspectCommit>
            {
                new SuspectCommit
                {
                    CommitHash = "a3f89b1c7d2e4f5061728394a5b6c7d8e9f01234",
                    Author = "Alex Mercer <alex@example.com>",
                    CommitMessage = "refactor(scene): move WeaponHolder node under CharacterRig hierarchy",
                    Timestamp = "2026-08-15T14:22:10Z",
                    ModifiedFiles = new List<string> { "Source/Combat/WeaponController.cs", "Scenes/Player.tscn" },
                    DiffSummary = "- NodePath(\"/root/World/Level_01/Player/WeaponHolder\")\n+ NodePath(\"CharacterRig/Armature/Hand_R/WeaponSlot\")"
                },
                new SuspectCommit
                {
                    CommitHash = "c4d7e2a9b8f1035768249153b6c7d8e9f0a1b2c3",
                    Author = "Devon Vance <devon@example.com>",
                    CommitMessage = "feat(physics): implement asynchronous raycast sweep for character movement",
                    Timestamp = "2026-08-16T09:45:00Z",
                    ModifiedFiles = new List<string> { "Source/Physics/PlayerCharacter3D.cs" },
                    DiffSummary = "Omitted null check on KinematicCollision3D.GetCollider() when concurrent body is despawned in same tick."
                },
                new SuspectCommit
                {
                    CommitHash = "f9a8b7c6d5e4f32109876543210fedcba9876543",
                    Author = "Elena Rostova <elena@example.com>",
                    CommitMessage = "feat(rendering): add chromatic aberration and vignette compute shader",
                    Timestamp = "2026-08-17T18:12:44Z",
                    ModifiedFiles = new List<string> { "Source/Rendering/CustomPostProcessPipeline.cs", "Shaders/PostProcess.glsl" },
                    DiffSummary = "Added uniform buffer at binding 2 without updating UniformSetCreate descriptor layout."
                },
                new SuspectCommit
                {
                    CommitHash = "e1f2a3b4c5d6e7f809182736455463728190a1b2",
                    Author = "Marcus Thorne <marcus@example.com>",
                    CommitMessage = "perf(world): offload voxel chunk mesh generation to background Task workers",
                    Timestamp = "2026-08-18T11:05:22Z",
                    ModifiedFiles = new List<string> { "Source/World/ChunkRenderer.cs" },
                    DiffSummary = "Accessed GodotObject instance reference from thread pool worker without locking against QueueFree() in main loop."
                },
                new SuspectCommit
                {
                    CommitHash = "b2c3d4e5f6a7b8c90123456789abcdef01234567",
                    Author = "Sophia Chen <sophia@example.com>",
                    CommitMessage = "ui(hud): recreate player health bar widget on scene respawn",
                    Timestamp = "2026-08-19T16:30:15Z",
                    ModifiedFiles = new List<string> { "Source/Gameplay/HealthComponent.cs", "Source/UI/HealthBar.cs" },
                    DiffSummary = "Failed to disconnect HealthChanged signal when disposing old HealthBar instance during respawn."
                },
                new SuspectCommit
                {
                    CommitHash = "d8e9f01a2b3c4d5e6f7a8b9c0d1e2f3a4b5c6d7e",
                    Author = "Liam O'Connor <liam@example.com>",
                    CommitMessage = "ai(navigation): optimize waypoint path stepping for patrol agents",
                    Timestamp = "2026-08-20T08:14:50Z",
                    ModifiedFiles = new List<string> { "Source/AI/EnemyNavigationController.cs" },
                    DiffSummary = "Assumed MapGetPath() always returns at least 1 waypoint; failed to guard against empty path during navmesh rebake."
                }
            };
        }
    }
}
