using System;
using UnityEngine;

namespace OrbitalDecay
{
    public static class DecayCalculator
    {
        /// <summary>
        /// Calculates the decay force on a vessel based on altitude
        /// Decay is strongest at low altitude and exponentially decreases to 0 at 3000km
        /// </summary>
        public static Vector3d CalculateDecayForce(Vessel vessel, float solarMultiplier)
        {
            if (!Settings.EnableDecay || vessel == null || vessel.orbit == null)
                return Vector3d.zero;

            // Get altitude above sea level
            double altitude = vessel.altitude;
            CelestialBody body = vessel.mainBody;

            // If altitude is above cutoff, no decay
            if (altitude >= Settings.DecayCutoffAltitude)
                return Vector3d.zero;

            // Check if vessel should be exempt
            if (ShouldExemptVessel(vessel))
                return Vector3d.zero;

            // Calculate atmospheric density factor
            double atmosphereDensity = GetAtmosphericDensity(vessel, body, altitude);

            // Calculate decay strength based on altitude (exponential falloff)
            // At 0km: full strength, at 3000km: 0 strength
            float altitudeRatio = (float)(altitude / Settings.DecayCutoffAltitude);
            float decayStrength = Mathf.Exp(-altitudeRatio * 5f); // Exponential falloff

            // Calculate cross-sectional area approximation
            float crossSection = CalculateCrossSection(vessel);

            // Velocity factor (faster = more drag)
            double velocity = vessel.obt_velocity.magnitude;
            double velocityFactor = velocity * velocity; // Quadratic with velocity

            // Base decay force calculation
            double baseForce = atmosphereDensity * crossSection * velocityFactor * decayStrength;

            // Apply multipliers
            baseForce *= Settings.BaseDecayMultiplier;
            baseForce *= solarMultiplier;

            // Scale factor for game balance (tunable)
            baseForce *= 0.0001; // Adjusted for reasonable decay rates

            // Force direction (opposite to velocity)
            Vector3d forceDirection = -vessel.obt_velocity.normalized;

            return forceDirection * baseForce;
        }

        /// <summary>
        /// Gets atmospheric density at altitude
        /// </summary>
        private static double GetAtmosphericDensity(Vessel vessel, CelestialBody body, double altitude)
        {
            if (!body.atmosphere)
                return 0.0;

            // Use KSP's atmospheric density calculation if in atmosphere
            if (altitude < body.atmosphereDepth)
            {
                return vessel.atmDensity;
            }

            // Extended atmosphere model for above atmosphere but below decay cutoff
            // This simulates upper atmosphere / exosphere
            double extendedDensity = 0.000001 * Math.Exp(-altitude / (Settings.DecayCutoffAltitude * 0.3));
            return extendedDensity;
        }

        /// <summary>
        /// Approximates vessel cross-sectional area
        /// </summary>
        private static float CalculateCrossSection(Vessel vessel)
        {
            // Use vessel mass as proxy for size
            // Larger/heavier vessels have more drag
            float baseCrossSection = 10f; // m²
            float massScaling = Mathf.Log10((float)vessel.totalMass + 1f);

            return baseCrossSection * (1f + massScaling);
        }

        /// <summary>
        /// Checks if vessel should be exempt from decay
        /// </summary>
        private static bool ShouldExemptVessel(Vessel vessel)
        {
            if (Settings.ExemptLandedVessels && vessel.Landed)
                return true;

            if (Settings.ExemptSplashedVessels && vessel.Splashed)
                return true;

            return false;
        }

        /// <summary>
        /// Estimates time until orbit decay (days) at current rate
        /// </summary>
        public static double EstimateDecayTime(Vessel vessel, float solarMultiplier)
        {
            if (vessel == null || vessel.orbit == null)
                return double.PositiveInfinity;

            double altitude = vessel.altitude;

            if (altitude >= Settings.DecayCutoffAltitude)
                return double.PositiveInfinity;

            if (ShouldExemptVessel(vessel))
                return double.PositiveInfinity;

            // Calculate decay rate (m/s)
            Vector3d decayForce = CalculateDecayForce(vessel, solarMultiplier);
            double decayAcceleration = decayForce.magnitude / vessel.totalMass;

            if (decayAcceleration < 0.00001)
                return double.PositiveInfinity;

            // Rough estimate: time = altitude / decay_rate
            // This is simplified but gives good approximation
            double orbitalPeriod = vessel.orbit.period;
            double altitudeLossPerOrbit = decayAcceleration * orbitalPeriod;

            if (altitudeLossPerOrbit < 0.001)
                return double.PositiveInfinity;

            double orbitsUntilDecay = altitude / altitudeLossPerOrbit;
            double secondsUntilDecay = orbitsUntilDecay * orbitalPeriod;
            double daysUntilDecay = secondsUntilDecay / 21600.0; // Kerbin day = 6 hours

            return daysUntilDecay;
        }

        /// <summary>
        /// Calculates ΔV needed to counteract decay for specified time period (days)
        /// </summary>
        public static double CalculateStationKeepingDeltaV(Vessel vessel, float solarMultiplier, double days)
        {
            if (vessel == null || vessel.orbit == null)
                return 0.0;

            Vector3d decayForce = CalculateDecayForce(vessel, solarMultiplier);
            double decayAcceleration = decayForce.magnitude / vessel.totalMass;

            double seconds = days * 21600.0; // Days to seconds
            double deltaV = decayAcceleration * seconds;

            return deltaV;
        }
    }
}
