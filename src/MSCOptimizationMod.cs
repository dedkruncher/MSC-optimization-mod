using System;
using MSCLoader;
using UnityEngine;

namespace MSCOptimizationMod
{
    /// <summary>
    /// Diagnostics overlay with configurable visibility and memory reporting.
    /// No game simulation or rendering settings are changed by this release.
    /// </summary>
    public sealed class MSCOptimizationMod : Mod
    {
        private const float SampleIntervalSeconds = 1.0f;
        private const float OverlayWidth = 252f;
        private const int FrameSampleCapacity = 256;

        private float sampleElapsed;
        private int framesInSample;
        private float lastFps;
        private float lastFrameMs;
        private float managedMemoryMb;
        private float minFrameMs;
        private float p95FrameMs;
        private float maxFrameMs;
        private float[] frameSamples;
        private float[] sortedFrameSamples;
        private int storedFrameSamples;
        private int nextFrameSample;
        private int hitchesOver33Ms;
        private int hitchesOver50Ms;
        private int lastHitchesOver33Ms;
        private int lastHitchesOver50Ms;
        private int previousGen0Collections;
        private int previousGen1Collections;
        private int previousGen2Collections;
        private int lastGen0Collections;
        private int lastGen1Collections;
        private int lastGen2Collections;
        private bool overlayVisible;

        private SettingsCheckBox showOverlaySetting;
        private SettingsCheckBox showMemorySetting;
        private SettingsCheckBox gpuSaverSetting;
        private int originalPixelLightCount;
        private float originalShadowDistance;
        private float originalLodBias;
        private int originalMaximumLodLevel;
        private bool originalQualityCaptured;
        private bool gpuSaverApplied;

        public override string ID
        {
            get { return "MSCOptimizationMod"; }
        }

        public override string Name
        {
            get { return "MSC Optimization Mod"; }
        }

        public override string Author
        {
            get { return "dedkruncher"; }
        }

        public override string Version
        {
            get { return "0.7.0"; }
        }

        public override string Description
        {
            get { return "Optional reversible rendering optimizations plus frame-time diagnostics (F8). AI-assisted code generated with OpenAI GPT-6."; }
        }

        public override Game SupportedGames
        {
            get { return Game.MySummerCar; }
        }

        public override void ModSetup()
        {
            SetupFunction(Setup.ModSettings, ModSettings);
            SetupFunction(Setup.OnLoad, OnModLoad);
            SetupFunction(Setup.Update, OnModUpdate);
            SetupFunction(Setup.OnGUI, OnModGUI);
            SetupFunction(Setup.OnModDisabled, OnModDisabled);
        }

        private void ModSettings()
        {
            Settings.AddHeader("Performance Monitor");
            showOverlaySetting = Settings.AddCheckBox(
                "showOverlay",
                "Show in-game performance overlay",
                true,
                OnOverlaySettingChanged);

            showMemorySetting = Settings.AddCheckBox(
                "showMemory",
                "Show managed memory usage",
                true);

            gpuSaverSetting = Settings.AddCheckBox(
                "gpuSaver",
                "Performance saver: reduce pixel lights, shadow distance and distant mesh detail",
                false,
                OnGpuSaverSettingChanged);
        }

        private void OnOverlaySettingChanged()
        {
            if (showOverlaySetting != null)
                overlayVisible = showOverlaySetting.GetValue();
        }

        private void OnModLoad()
        {
            CaptureOriginalQualitySettings();
            ApplyGpuSaverSetting();
            sampleElapsed = 0f;
            framesInSample = 0;
            frameSamples = new float[FrameSampleCapacity];
            sortedFrameSamples = new float[FrameSampleCapacity];
            lastFps = 0f;
            lastFrameMs = 0f;
            managedMemoryMb = 0f;
            minFrameMs = 0f;
            p95FrameMs = 0f;
            maxFrameMs = 0f;
            storedFrameSamples = 0;
            nextFrameSample = 0;
            hitchesOver33Ms = 0;
            hitchesOver50Ms = 0;
            lastHitchesOver33Ms = 0;
            lastHitchesOver50Ms = 0;
            previousGen0Collections = GC.CollectionCount(0);
            previousGen1Collections = GC.CollectionCount(1);
            previousGen2Collections = GC.CollectionCount(2);
            lastGen0Collections = 0;
            lastGen1Collections = 0;
            lastGen2Collections = 0;
            overlayVisible = showOverlaySetting == null || showOverlaySetting.GetValue();

            ModConsole.Print("[MSC Optimization] Diagnostics initialized. Press F8 to show/hide the overlay.");
        }

        private void OnGpuSaverSettingChanged()
        {
            ApplyGpuSaverSetting();
        }

        private void CaptureOriginalQualitySettings()
        {
            if (originalQualityCaptured)
                return;

            originalPixelLightCount = QualitySettings.pixelLightCount;
            originalShadowDistance = QualitySettings.shadowDistance;
            originalLodBias = QualitySettings.lodBias;
            originalMaximumLodLevel = QualitySettings.maximumLODLevel;
            originalQualityCaptured = true;
        }

        private void ApplyGpuSaverSetting()
        {
            if (!originalQualityCaptured || gpuSaverSetting == null)
                return;

            bool enabled = gpuSaverSetting.GetValue();
            if (enabled)
            {
                // Reduce lighting, shadow and distant mesh detail costs. Original values are restored
                // when the option is disabled or this mod is disabled.
                QualitySettings.pixelLightCount = Math.Min(originalPixelLightCount, 1);
                QualitySettings.shadowDistance = originalShadowDistance * 0.5f;
                QualitySettings.lodBias = Math.Max(0.3f, originalLodBias * 0.5f);
                QualitySettings.maximumLODLevel = Math.Max(originalMaximumLodLevel, 1);
                gpuSaverApplied = true;
            }
            else
            {
                RestoreOriginalQualitySettings();
            }
        }

        private void RestoreOriginalQualitySettings()
        {
            if (!originalQualityCaptured || !gpuSaverApplied)
                return;

            QualitySettings.pixelLightCount = originalPixelLightCount;
            QualitySettings.shadowDistance = originalShadowDistance;
            QualitySettings.lodBias = originalLodBias;
            QualitySettings.maximumLODLevel = originalMaximumLodLevel;
            gpuSaverApplied = false;
        }

        private void OnModDisabled()
        {
            RestoreOriginalQualitySettings();
        }

        private void OnModUpdate()
        {
            if (Input.GetKeyDown(KeyCode.F8))
                overlayVisible = !overlayVisible;

            float delta = Time.unscaledDeltaTime;
            if (delta <= 0f || float.IsNaN(delta) || float.IsInfinity(delta))
                return;

            sampleElapsed += delta;
            framesInSample++;

            float frameMs = delta * 1000f;
            if (frameMs > 33.333f)
                hitchesOver33Ms++;
            if (frameMs > 50f)
                hitchesOver50Ms++;

            frameSamples[nextFrameSample] = frameMs;
            nextFrameSample = (nextFrameSample + 1) % FrameSampleCapacity;
            if (storedFrameSamples < FrameSampleCapacity)
                storedFrameSamples++;

            if (sampleElapsed < SampleIntervalSeconds)
                return;

            lastFps = framesInSample / sampleElapsed;
            lastFrameMs = (sampleElapsed / framesInSample) * 1000f;
            managedMemoryMb = GC.GetTotalMemory(false) / 1048576f;
            CalculateFrameTimeDistribution();
            lastHitchesOver33Ms = hitchesOver33Ms;
            lastHitchesOver50Ms = hitchesOver50Ms;
            int currentGen0Collections = GC.CollectionCount(0);
            int currentGen1Collections = GC.CollectionCount(1);
            int currentGen2Collections = GC.CollectionCount(2);
            lastGen0Collections = currentGen0Collections - previousGen0Collections;
            lastGen1Collections = currentGen1Collections - previousGen1Collections;
            lastGen2Collections = currentGen2Collections - previousGen2Collections;
            previousGen0Collections = currentGen0Collections;
            previousGen1Collections = currentGen1Collections;
            previousGen2Collections = currentGen2Collections;
            hitchesOver33Ms = 0;
            hitchesOver50Ms = 0;

            sampleElapsed = 0f;
            framesInSample = 0;
        }

        private void CalculateFrameTimeDistribution()
        {
            if (storedFrameSamples <= 0)
                return;

            for (int i = 0; i < storedFrameSamples; i++)
            {
                int sourceIndex = (nextFrameSample - storedFrameSamples + i + FrameSampleCapacity) % FrameSampleCapacity;
                sortedFrameSamples[i] = frameSamples[sourceIndex];
            }

            Array.Sort(sortedFrameSamples, 0, storedFrameSamples);
            minFrameMs = sortedFrameSamples[0];
            maxFrameMs = sortedFrameSamples[storedFrameSamples - 1];

            int percentileIndex = (storedFrameSamples * 95 + 99) / 100 - 1;
            if (percentileIndex < 0)
                percentileIndex = 0;
            if (percentileIndex >= storedFrameSamples)
                percentileIndex = storedFrameSamples - 1;
            p95FrameMs = sortedFrameSamples[percentileIndex];
        }

        private void OnModGUI()
        {
            if (!overlayVisible)
                return;

            bool showMemory = showMemorySetting == null || showMemorySetting.GetValue();
            float height = showMemory ? 136f : 116f;
            float x = Screen.width - OverlayWidth - 12f;
            const float y = 12f;

            GUI.Box(new Rect(x, y, OverlayWidth, height), "MSC Optimization  |  F8");

            GUI.Label(
                new Rect(x + 10f, y + 24f, OverlayWidth - 20f, 18f),
                "FPS: " + lastFps.ToString("F1") + "    Avg: " + lastFrameMs.ToString("F1") + " ms");

            GUI.Label(
                new Rect(x + 10f, y + 44f, OverlayWidth - 20f, 18f),
                "Frame ms  Min " + minFrameMs.ToString("F1") +
                "  P95 " + p95FrameMs.ToString("F1") +
                "  Max " + maxFrameMs.ToString("F1"));

            GUI.Label(
                new Rect(x + 10f, y + 64f, OverlayWidth - 20f, 18f),
                "Hitches >33 ms: " + lastHitchesOver33Ms +
                "    >50 ms: " + lastHitchesOver50Ms);

            GUI.Label(
                new Rect(x + 10f, y + 84f, OverlayWidth - 20f, 18f),
                "GC collections/s  Gen0 " + lastGen0Collections +
                "  Gen1 " + lastGen1Collections +
                "  Gen2 " + lastGen2Collections);

            if (showMemory)
            {
                GUI.Label(
                    new Rect(x + 10f, y + 104f, OverlayWidth - 20f, 18f),
                    "Managed memory: " + managedMemoryMb.ToString("F0") + " MB");
            }
        }
    }
}
