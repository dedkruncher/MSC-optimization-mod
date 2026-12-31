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
        private bool overlayVisible;

        private SettingsCheckBox showOverlaySetting;
        private SettingsCheckBox showMemorySetting;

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
            get { return "0.5.0"; }
        }

        public override string Description
        {
            get { return "Frame-time diagnostics with rolling percentiles and hitch counts (F8). No gameplay changes yet. AI-assisted code generated with OpenAI GPT-6."; }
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
        }

        private void OnOverlaySettingChanged()
        {
            if (showOverlaySetting != null)
                overlayVisible = showOverlaySetting.GetValue();
        }

        private void OnModLoad()
        {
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
            overlayVisible = showOverlaySetting == null || showOverlaySetting.GetValue();

            ModConsole.Print("[MSC Optimization] Diagnostics initialized. Press F8 to show/hide the overlay.");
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
            float height = showMemory ? 116f : 94f;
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

            if (showMemory)
            {
                GUI.Label(
                    new Rect(x + 10f, y + 84f, OverlayWidth - 20f, 18f),
                    "Managed memory: " + managedMemoryMb.ToString("F0") + " MB");
            }
        }
    }
}
