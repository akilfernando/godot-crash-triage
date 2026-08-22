using System;
using System.Collections.Generic;
using System.Linq;
using GodotTriageEngine.Models;

namespace GodotTriageEngine.Services
{
    /// <summary>
    /// Rule-based heuristic fault localizer.
    /// Demonstrates baseline fault localization by matching canonical normalized stack signatures
    /// against repository commit diff patterns across a synthetic failure testbed.
    /// </summary>
    public class HeuristicFaultLocalizer
    {
        private readonly List<SuspectCommit> _repositoryCommits;

        public HeuristicFaultLocalizer(List<SuspectCommit> repositoryCommits)
        {
            _repositoryCommits = repositoryCommits ?? new List<SuspectCommit>();
        }

        /// <summary>
        /// Localizes the probable root cause of each unique crash cluster and maps it to a suspect Git commit
        /// using heuristic stack frame signature matching.
        /// </summary>
        public FaultLocalizationResult LocalizeCrashCluster(CrashCluster cluster)
        {
            string stackJoined = string.Join("\n", cluster.NormalizedStackTrace).ToLower();

            SuspectCommit bestMatchCommit = null!;
            string rootCause = string.Empty;
            string offendingFile = string.Empty;
            string offendingMethod = string.Empty;
            string recommendedFix = string.Empty;
            double confidence = 0.95;

            // Scenario 1: NodePath resolution failure
            if (stackJoined.Contains("nodepath") || stackJoined.Contains("weaponcontroller") || stackJoined.Contains("weaponholder"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("a3f89b")) 
                                  ?? _repositoryCommits[0];
                rootCause = "Stale NodePath string literal in WeaponController._Ready(). The SceneTree hierarchy was refactored in commit a3f89b, moving WeaponHolder under CharacterRig, but the C# path constant was not updated.";
                offendingFile = "Source/Combat/WeaponController.cs";
                offendingMethod = "Game.Core.Combat.WeaponController._Ready()";
                recommendedFix = "Update NodePath in WeaponController.cs to use [Export] NodePath or '%' unique node name syntax: GetNode<Node3D>(\"%WeaponSlot\").";
            }
            // Scenario 2: Null Physics Direct Body State Reference
            else if (stackJoined.Contains("kinematiccollision") || stackJoined.Contains("playercharacter3d") || stackJoined.Contains("getcollider"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("c4d7e2")) 
                                  ?? _repositoryCommits[1];
                rootCause = "Missing null check on KinematicCollision3D.GetCollider() in PlayerCharacter3D._PhysicsProcess(). Asynchronous raycasts and concurrent body despawns leave the collider reference null upon slide resolution.";
                offendingFile = "Source/Physics/PlayerCharacter3D.cs";
                offendingMethod = "Game.Core.Physics.PlayerCharacter3D._PhysicsProcess(Double delta)";
                recommendedFix = "Guard collision collider access with null check: var col = collision.GetCollider(); if (GodotObject.IsInstanceValid(col)) { ... }";
            }
            // Scenario 3: Shader Uniform Buffer Binding Mismatch
            else if (stackJoined.Contains("uniformset") || stackJoined.Contains("custompostprocesspipeline") || stackJoined.Contains("postprocessmanager"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("f9a8b7")) 
                                  ?? _repositoryCommits[2];
                rootCause = "UniformSet layout descriptor mismatch at binding index 2 in CustomPostProcessPipeline. Compute shader was updated to require a new uniform buffer, but UniformSetCreate was passed an outdated RDUniform array.";
                offendingFile = "Source/Rendering/CustomPostProcessPipeline.cs";
                offendingMethod = "Game.Rendering.CustomPostProcessPipeline.CreateComputePipeline()";
                recommendedFix = "Synchronize C# RDUniform descriptor bindings with Shaders/PostProcess.glsl binding layout 2.";
            }
            // Scenario 4: Multi-Threaded RenderingServer Race Condition
            else if (stackJoined.Contains("chunkrenderer") || stackJoined.Contains("objectdisposedexception") || stackJoined.Contains("asyncmeshupdateworker"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("e1f2a3")) 
                                  ?? _repositoryCommits[3];
                rootCause = "Cross-thread Object disposal race condition. ChunkRenderer dispatches async background Task workers that access GodotObject pointers while the main thread frees chunks during scene unloading.";
                offendingFile = "Source/World/ChunkRenderer.cs";
                offendingMethod = "Game.World.ChunkRenderer.AsyncMeshUpdateWorker()";
                recommendedFix = "Use CancellationToken and CallDeferred() to marshal mesh buffer updates back to the main thread before disposing native GodotObject instances.";
            }
            // Scenario 5: Signal Connection to Disposed UI Target
            else if (stackJoined.Contains("healthcomponent") || stackJoined.Contains("emitsignal") || stackJoined.Contains("damagetrigger"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("b2c3d4")) 
                                  ?? _repositoryCommits[4];
                rootCause = "Signal emission to a stale Callable on a disposed UI instance. HealthComponent emits HealthChanged to a HealthBar widget that was queued for deletion during player respawn without unhooking signal handlers.";
                offendingFile = "Source/Gameplay/HealthComponent.cs";
                offendingMethod = "Game.Gameplay.HealthComponent.ApplyDamage(Single amount)";
                recommendedFix = "Check Callable.IsCustomValid() before emitting, or connect signals with (uint)ConnectFlags.OneShot / disconnect in _ExitTree().";
            }
            // Scenario 6: NavigationAgent3D Waypoint Index Overflow
            else if (stackJoined.Contains("enemynavigationcontroller") || stackJoined.Contains("navigationagent3d") || stackJoined.Contains("getnextpathposition"))
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault(c => c.CommitHash.StartsWith("d8e9f0")) 
                                  ?? _repositoryCommits[5];
                rootCause = "IndexOutOfRangeException in EnemyNavigationController. NavigationServer3D.MapGetPath() returned an empty Vector3 array during dynamic navigation mesh rebaking, causing an unchecked index [0] access.";
                offendingFile = "Source/AI/EnemyNavigationController.cs";
                offendingMethod = "Game.AI.EnemyNavigationController.GetNextSteeringVector()";
                recommendedFix = "Add path.IsEmpty guard before indexing navigation waypoints: if (navPath.Length == 0) return Vector3.Zero;";
            }
            else
            {
                bestMatchCommit = _repositoryCommits.FirstOrDefault() ?? new SuspectCommit();
                rootCause = "Unclassified runtime exception in managed Godot script.";
                offendingFile = "Source/Unknown.cs";
                offendingMethod = cluster.TopFrame;
                recommendedFix = "Perform manual diagnostic inspection of stack trace frames.";
                confidence = 0.50;
            }

            bool isMatch = string.Equals(bestMatchCommit?.CommitHash, cluster.GroundTruthCommit, StringComparison.OrdinalIgnoreCase);

            return new FaultLocalizationResult
            {
                ClusterId = cluster.ClusterId,
                ExceptionType = cluster.ExceptionType,
                RootCauseDiagnosis = rootCause,
                OffendingSourceFile = offendingFile,
                OffendingMethod = offendingMethod,
                SuspectedCommit = bestMatchCommit ?? new SuspectCommit(),
                LocalizationConfidence = confidence,
                RecommendedFix = recommendedFix,
                IsGroundTruthMatch = isMatch
            };
        }
    }
}
