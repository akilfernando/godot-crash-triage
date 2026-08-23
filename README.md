# Godot 4 C# Crash Log Triage & Fault Localization Prototype

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512bd4.svg)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

An exploratory .NET 8 CLI console application developed by **Akil Fernando** designed to ingest raw, noisy game engine crash logs (specifically Godot 4 C# / Mono), strip dynamic memory and thread pointers, normalize stack frames, and cluster identical failure points for automated deduplication and fault localization.

---

> [!NOTE]
> **Exploratory Prototype & Synthetic Fixture Disclosure**
> This tool is an engineering prototype and architectural demonstration. The 50 crash logs, stack traces, and commit diffs evaluated in `triage_engine_results.json` are **synthetically generated fixtures** modeling common Godot 4 failure archetypes (SceneTree reparenting, physics raycast race conditions, compute shader layout mismatches). They validate deduplication and heuristic localization logic on controlled failure models.

---

## 1. Motivation & Technical Background

Modern game engines like Godot 4 blend native C++ engine runtimes with managed scripting layers (C# / .NET). Automated triage and deduplication of production crash logs in game development face several key hurdles:

1. **Dynamic Pointer & Runtime Noise**: Every crash instance contains unique dynamic virtual memory addresses (`0x7ff7a1b2c3d0`), thread IDs (`[TID 0x4f82]`), process IDs, timestamps, and local developer file paths that prevent exact string matching.
2. **Engine Glue Code Interleaving**: Stack traces interleave native engine glue calls (`godotsharp_method_bind_ptrcall`) with gameplay C# scripts.
3. **High Volume Duplication**: A single unhandled exception in a game update loop (`_Process` or `_PhysicsProcess`) can emit hundreds of duplicate crash logs per second across client sessions.

This prototype demonstrates a high-throughput normalization and deduplication pipeline that maps noisy crash instances down to canonical failure clusters.

---

## 2. Architecture & Pipeline

```
godot_triage_engine/
├── godot_triage_engine.csproj      # .NET 8 CLI console configuration
├── Program.cs                      # Main orchestration pipeline & benchmark runner
├── Models/
│   └── CrashLog.cs                 # Data structures, cluster models & JSON schemas
├── Services/
│   ├── DeduplicationEngine.cs      # Memory-independent regex normalization & SHA-256
│   ├── HeuristicFaultLocalizer.cs  # Rule-based commit diff mapping baseline
│   └── SyntheticLogGenerator.cs    # Simulated Godot 4 C# crash stream fixture generator
├── triage_engine_results.json      # Exported deduplication & localization results
└── README.md                       # Documentation & technical specification
```

---

## 3. Key Capabilities

### A. Memory-Independent Stack Frame Normalization
`DeduplicationEngine.cs` strips dynamic virtual memory pointers, hex offsets, thread IDs, timestamps, and local drive prefixes. It isolates the underlying method signature and file path, then computes a deterministic SHA-256 fingerprint for the normalized trace.

### B. 88% Deduplication Rate on Test Fixtures
On a benchmark suite of 50 synthetic crash logs across 6 common failure archetypes, the engine successfully collapses 50 raw logs into **6 canonical clusters** with zero false merges.

### C. Simulated Godot 4 Failure Archetypes:
1. **NodePath Resolution Break**: Stale node string literals when dynamic SceneTree reparenting occurs (`Node.GetNode<T>()`).
2. **Null PhysicsDirectBodyState3D Reference**: Missing null check on `KinematicCollision3D.GetCollider()` when bodies despawn concurrently during async raycasts.
3. **Shader UniformSet Layout Mismatch**: Descriptor set layout mismatches during dynamic compute pipeline creation.
4. **Multi-Threaded RenderingServer Race**: Cross-thread access to native `GodotObject` pointers during asynchronous voxel chunk updates.
5. **Signal Emission to Disposed Instance**: Calling `EmitSignal` targeting an already queued-for-deletion UI Callable.
6. **NavigationAgent3D Waypoint Index Overflow**: Unchecked index `[0]` access when dynamic navigation mesh rebaking returns an empty Vector3 array.

### D. Heuristic Fault Localization
`HeuristicFaultLocalizer.cs` implements a rule-based baseline that matches top-of-stack method signatures against recent repository commit diffs to isolate suspect commits.

---

## 4. Setup & Usage

### Prerequisites
* [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer

### Building and Running
```bash
# Clone the repository
git clone https://github.com/akilfernando/godot-crash-triage.git
cd godot-crash-triage

# Restore dependencies and build
dotnet restore
dotnet build -c Release

# Execute triage pipeline on synthetic test stream
dotnet run -c Release
```

---

## 5. License
Distributed under the MIT License. See [LICENSE](LICENSE) for details.
