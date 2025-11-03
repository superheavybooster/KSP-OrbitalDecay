using System;
using UnityEngine;

namespace OrbitalDecay
{
    public class SolarCycleManager
    {
        private double cycleStartTime;
        private double currentCycleProgress; // 0.0 to 1.0

        public SolarCycleManager()
        {
            cycleStartTime = Planetarium.GetUniversalTime();
        }

        public void Update()
        {
            if (!Settings.EnableSolarCycle)
            {
                currentCycleProgress = 0.5; // Neutral
                return;
            }

            double currentTime = Planetarium.GetUniversalTime();
            double elapsedTime = currentTime - cycleStartTime;
            double cycleLengthSeconds = Settings.SolarCycleLength * 21600.0; // Kerbin days to seconds

            // Progress through cycle (0 to 1)
            currentCycleProgress = (elapsedTime % cycleLengthSeconds) / cycleLengthSeconds;
        }

        /// <summary>
        /// Gets the current solar activity multiplier based on the cycle
        /// Uses a sine wave: 0.0 = solar minimum, 0.5 = solar maximum, 1.0 = solar minimum again
        /// </summary>
        public float GetSolarActivityMultiplier()
        {
            if (!Settings.EnableSolarCycle)
                return 1.0f;

            // Sine wave from min to max and back
            // At progress 0.0: minimum
            // At progress 0.5: maximum
            // At progress 1.0: minimum
            float sineValue = Mathf.Sin((float)currentCycleProgress * 2f * Mathf.PI);

            // Map from [-1, 1] to [min, max]
            float normalizedValue = (sineValue + 1f) / 2f; // Now [0, 1]
            float multiplier = Mathf.Lerp(Settings.SolarMinMultiplier, Settings.SolarMaxMultiplier, normalizedValue);

            return multiplier;
        }

        /// <summary>
        /// Gets the current phase of the solar cycle as a string
        /// </summary>
        public string GetCurrentPhase()
        {
            if (!Settings.EnableSolarCycle)
                return "Solar Cycle Disabled";

            if (currentCycleProgress < 0.2)
                return "Solar Minimum";
            else if (currentCycleProgress < 0.4)
                return "Rising Activity";
            else if (currentCycleProgress < 0.6)
                return "Solar Maximum";
            else if (currentCycleProgress < 0.8)
                return "Declining Activity";
            else
                return "Solar Minimum";
        }

        /// <summary>
        /// Gets progress through current cycle (0-100%)
        /// </summary>
        public float GetCycleProgress()
        {
            return (float)currentCycleProgress * 100f;
        }

        /// <summary>
        /// Gets days until next solar maximum
        /// </summary>
        public double GetDaysUntilSolarMax()
        {
            double targetProgress = 0.5;
            double progressToMax;

            if (currentCycleProgress < targetProgress)
                progressToMax = targetProgress - currentCycleProgress;
            else
                progressToMax = (1.0 - currentCycleProgress) + targetProgress;

            return progressToMax * Settings.SolarCycleLength;
        }

        /// <summary>
        /// Gets days until next solar minimum
        /// </summary>
        public double GetDaysUntilSolarMin()
        {
            double progressToMin;

            if (currentCycleProgress < 0.5)
                progressToMin = 1.0 - currentCycleProgress;
            else
                progressToMin = 1.0 - currentCycleProgress;

            return progressToMin * Settings.SolarCycleLength;
        }

        public void Reset()
        {
            cycleStartTime = Planetarium.GetUniversalTime();
            currentCycleProgress = 0.0;
        }
    }
}
