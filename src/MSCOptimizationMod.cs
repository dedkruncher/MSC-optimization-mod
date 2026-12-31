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
        private const float OverlayWidth = 224f;

        private float sampleElapsed;
        private int framesInSample;
        private float lastFps;
        private float lastFrameMs;
        private float managedMemoryMb;
        private bool overlayVisible = true;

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
            get { return "0.3.0"; }
        }

        public override string Description
        {
            get { return "Configurable performance diagnostics overlay (F8). No gameplay changes yet. AI-assisted code generated with OpenAI GPT-6."; }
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
            lastFps = 0f;
            lastFrameMs = 0f;
            managedMemoryMb = 0f;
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

            if (sampleElapsed < SampleIntervalSeconds)
                return;

            lastFps = framesInSample / sampleElapsed;
            lastFrameMs = (sampleElapsed / framesInSample) * 1000f;
            managedMemoryMb = GC.GetTotalMemory(false) / 1048576f;

            sampleElapsed = 0f;
            framesInSample = 0;
        }

        private void OnModGUI()
        {
            if (!overlayVisible)
                return;

            bool showMemory = showMemorySetting == null || showMemorySetting.GetValue();
            float height = showMemory ? 76f : 54f;
            float x = Screen.width - OverlayWidth - 12f;
            const float y = 12f;

            GUI.Box(new Rect(x, y, OverlayWidth, height), "MSC Optimization  |  F8");

            GUI.Label(
                new Rect(x + 10f, y + 24f, OverlayWidth - 20f, 18f),
                "FPS: " + lastFps.ToString("F1") + "    Frame: " + lastFrameMs.ToString("F1") + " ms");

            if (showMemory)
            {
                GUI.Label(
                    new Rect(x + 10f, y + 44f, OverlayWidth - 20f, 18f),
                    "Managed memory: " + managedMemoryMb.ToString("F0") + " MB");
            }
        }
    }
}
