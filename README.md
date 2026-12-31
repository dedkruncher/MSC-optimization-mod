# MSC Optimization Mod

An experimental performance and diagnostics mod for **My Summer Car**, built for **MSCLoader**.

## Goals

- Improve frame-time consistency and reduce avoidable work.
- Profile CPU-side update costs before changing game behavior.
- Add opt-in, independently configurable optimizations.
- Preserve gameplay, saves, and compatibility with other mods.

## Target compatibility

- My Summer Car build: `250908-04` (Steam build `20171487`)
- MSCLoader: `1.4.2` (API documentation identifies assembly version `1.4.2.410`)

These are the target versions supplied for development. Runtime compatibility still needs an in-game load test.

## Current status

**Diagnostics prototype (v0.2.0).** Displays a small in-game overlay with sampled FPS, average frame time, and managed-memory usage. Press `F8` to show or hide it. It does not yet alter physics, AI, rendering, object activation, or save data. No performance gain is claimed until measured in-game.

## Requirements

- My Summer Car
- MSCLoader 1.2+ (developed against the modern `ModSetup` lifecycle)
- .NET Framework 3.5 reference assemblies / compatible build tools
- The game's managed assemblies

## Build

Set `MSC_MANAGED` to the game's `mysummercar_Data/Managed` directory, then build:

```powershell
$env:MSC_MANAGED = "C:\Games\My Summer Car\mysummercar_Data\Managed"
msbuild .\MSCOptimizationMod.csproj /p:Configuration=Release
```

The project references game and loader DLLs in place; do not copy those DLLs into this repository or distribute them.

Copy the resulting `MSCOptimizationMod.dll` into the MSCLoader Mods folder.

## Safety and compatibility

Performance changes will be introduced behind settings and validated separately. The mod will not Harmony-patch PlayMaker actions; MSCLoader's documentation warns that doing so can break state machines. Physics and AI changes require in-game testing and will remain disabled until validated.

## AI disclosure

This project was initially scaffolded with assistance from OpenAI GPT-6. AI-assisted contributions will be disclosed in assembly metadata as requested by MSCLoader's documentation.

## License

MIT. This license applies to this project's original source only, not to My Summer Car, MSCLoader, Unity, or other third-party components.
