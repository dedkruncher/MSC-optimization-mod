using System;
using MSCLoader;
using UnityEngine;

namespace MSCOptimizationMod
{
    /// <summary>
    /// Safe first-stage scaffold. It measures frame timing but does not change
    /// gameplay systems or global Unity settings.
    /// </summary>
    public sealed class MSCOptimizationMod : Mod
    {
        private const float SampleIntervalSeconds = 1.0f;

        private float sampleElapsed;
        private int framesInSample;
        private float lastFps;
        private float lastFrameMs;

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
            get { return "0.1.0"; }
        }

        public override string Description
        {
            get { return "Performance diagnostics prototype; no gameplay changes yet. AI-assisted code generated with OpenAI GPT-6."; }
        }

        public override Game SupportedGames
        {
            get { return Game.MySummerCar; }
        }

        public override void ModSetup()
        {
            SetupFunction(Setup.OnLoad, OnModLoad);
            SetupFunction(Setup.Update, OnModUpdate);
        }

        private void OnModLoad()
        {
            sampleElapsed = 0f;
            framesInSample = 0;
            lastFps = 0f;
            lastFrameMs = 0f;

            ModConsole.Print("[MSC Optimization] Initialized. Frame-time sampling is active; gameplay systems are unchanged.");
        }

        private void OnModUpdate()
        {
            float delta = Time.unscaledDeltaTime;
            if (delta <= 0f || float.IsNaN(delta) || float.IsInfinity(delta))
                return;

            sampleElapsed += delta;
            framesInSample++;

            if (sampleElapsed < SampleIntervalSeconds)
                return;

            lastFps = framesInSample / sampleElapsed;
            lastFrameMs = (sampleElapsed / framesInSample) * 1000f;

            sampleElapsed = 0f;
            framesInSample = 0;
        }
    }
}
