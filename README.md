# MSC Optimization Mod

An experimental performance and diagnostics mod for **My Summer Car**, built for **MSCLoader**.

## Goals

- Improve frame-time consistency and reduce avoidable work.
- Profile performance before changing game behavior.
- Add opt-in, independently configurable optimizations.
- Preserve gameplay, saves, and compatibility with other mods.

## Target compatibility

- My Summer Car build: `250908-04` (Steam build `20171487`)
- MSCLoader: `1.4.2` (API documentation identifies assembly version `1.4.2.410`)

These are the target versions supplied for development. Runtime compatibility still needs an in-game load test.

## Current status

**Diagnostics, fixed performance saver, opt-in adaptive rendering quality, and a checked Windows build script (v0.9.1).** Adds sampled FPS, average frame time, minimum frame time, 95th-percentile frame time (P95), maximum frame time, managed-memory usage, per-second hitch counts above 33.3 ms and 50 ms, and per-second .NET garbage-collection counts for generations 0, 1, and 2. The min/P95/max distribution uses a rolling fixed-size 256-frame buffer and is sorted once per sampling interval; the update loop does not allocate a new sample collection each frame. Hitch counts are reset after each one-second sampling interval. Press `F8` to show or hide the overlay. The MSCLoader settings page provides toggles for the overlay and memory line. GC counters report collections during the preceding sampling interval; they help identify whether managed-memory cleanup coincides with frame-time spikes, but do not measure collection pause duration. The optional fixed performance saver (off by default) caps pixel lights at one, halves shadow distance and LOD bias (minimum 0.3), and raises maximum LOD level to at least 1. The separate adaptive mode (also off by default) watches one-second FPS samples: after three consecutive intervals below 27 FPS it steps down rendering quality, and after eight consecutive intervals above 34 FPS it steps back up. It has two reduction levels and uses hysteresis to avoid rapid toggling. The adaptive controller changes only Unity rendering quality; it does not alter physics, AI, gameplay timing, or save data. Original quality values are restored when the mode is turned off or the mod is disabled. This trades some lighting, shadow, and distant mesh detail for potentially lower rendering cost; actual FPS impact depends on the scene and whether the game's objects use LOD Groups. Physics, AI, object activation, and save data are not changed. No performance gain is claimed until measured in-game.

## Requirements

- My Summer Car
- MSCLoader 1.4.2
- .NET Framework 3.5 reference assemblies / compatible build tools
- The game's managed assemblies

## Build

Set `MSC_MANAGED` to the game's `mysummercar_Data/Managed` directory. On Windows with Visual Studio Build Tools and .NET Framework 3.5 targeting support installed, run the checked build script:

```powershell
$env:MSC_MANAGED = "C:\Games\My Summer Car\mysummercar_Data\Managed"
.\build.ps1
```

The script validates both required DLL references, reports the MSCLoader assembly version, invokes MSBuild, and verifies that the output DLL exists. Direct MSBuild invocation remains supported.

The project references game and loader DLLs in place; do not copy those DLLs into this repository or distribute them. Before resolving references, MSBuild checks that `MSC_MANAGED`, `MSCLoader.dll`, and `UnityEngine.dll` are present and reports a direct error if a path is missing.

Copy the resulting `MSCOptimizationMod.dll` into the MSCLoader Mods folder.

## Safety and compatibility

Performance changes will be introduced behind settings and validated separately. The mod will not Harmony-patch PlayMaker actions; MSCLoader's documentation warns that doing so can break state machines. Physics and AI changes require in-game testing and will remain disabled until validated.

## AI disclosure

This project was initially scaffolded with assistance from OpenAI GPT-6. AI-assisted contributions are disclosed in the mod description and assembly metadata.

## License

MIT. This license applies to this project's original source only, not to My Summer Car, MSCLoader, Unity, or other third-party components.
