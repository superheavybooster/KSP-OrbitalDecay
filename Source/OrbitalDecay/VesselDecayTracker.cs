using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrbitalDecay
{
    public class VesselDecayData
    {
        public string vesselId;
        public double initialAltitude;
        public double currentAltitude;
        public double lastUpdateTime;
        public double totalAltitudeLoss;
        public bool warningShown;

        public VesselDecayData(string id, double altitude)
        {
            vesselId = id;
            initialAltitude = altitude;
            currentAltitude = altitude;
            lastUpdateTime = Planetarium.GetUniversalTime();
            totalAltitudeLoss = 0.0;
            warningShown = false;
        }
    }

    public class VesselDecayTracker
    {
        private Dictionary<string, VesselDecayData> trackedVessels;

        public VesselDecayTracker()
        {
            trackedVessels = new Dictionary<string, VesselDecayData>();
        }

        /// <summary>
        /// Tracks or updates a vessel's decay data
        /// </summary>
        public void TrackVessel(Vessel vessel)
        {
            if (vessel == null || vessel.orbit == null)
                return;

            string vesselId = vessel.id.ToString();

            if (!trackedVessels.ContainsKey(vesselId))
            {
                // New vessel
                trackedVessels[vesselId] = new VesselDecayData(vesselId, vessel.altitude);
                Debug.Log($"[OrbitalDecay] Now tracking vessel: {vessel.vesselName}");
            }
            else
            {
                // Update existing vessel
                VesselDecayData data = trackedVessels[vesselId];
                double altitudeLoss = data.currentAltitude - vessel.altitude;

                if (altitudeLoss > 0)
                {
                    data.totalAltitudeLoss += altitudeLoss;
                }

                data.currentAltitude = vessel.altitude;
                data.lastUpdateTime = Planetarium.GetUniversalTime();
            }
        }

        /// <summary>
        /// Gets decay data for a vessel
        /// </summary>
        public VesselDecayData GetVesselData(Vessel vessel)
        {
            if (vessel == null)
                return null;

            string vesselId = vessel.id.ToString();

            if (trackedVessels.ContainsKey(vesselId))
                return trackedVessels[vesselId];

            return null;
        }

        /// <summary>
        /// Checks if vessel needs a decay warning
        /// </summary>
        public bool ShouldWarnVessel(Vessel vessel, double estimatedDecayDays)
        {
            if (!Settings.ShowWarnings)
                return false;

            if (vessel == null || estimatedDecayDays > Settings.WarningThresholdDays)
                return false;

            VesselDecayData data = GetVesselData(vessel);
            if (data == null)
                return false;

            // Only warn once until warning is cleared
            if (data.warningShown)
                return false;

            return true;
        }

        /// <summary>
        /// Marks a vessel as warned
        /// </summary>
        public void MarkVesselWarned(Vessel vessel)
        {
            VesselDecayData data = GetVesselData(vessel);
            if (data != null)
            {
                data.warningShown = true;
            }
        }

        /// <summary>
        /// Clears warning flag for a vessel
        /// </summary>
        public void ClearVesselWarning(Vessel vessel)
        {
            VesselDecayData data = GetVesselData(vessel);
            if (data != null)
            {
                data.warningShown = false;
            }
        }

        /// <summary>
        /// Removes vessels that no longer exist
        /// </summary>
        public void CleanupOldVessels()
        {
            List<string> vesselsToRemove = new List<string>();

            foreach (var kvp in trackedVessels)
            {
                bool vesselExists = false;

                foreach (Vessel v in FlightGlobals.Vessels)
                {
                    if (v.id.ToString() == kvp.Key)
                    {
                        vesselExists = true;
                        break;
                    }
                }

                if (!vesselExists)
                {
                    vesselsToRemove.Add(kvp.Key);
                }
            }

            foreach (string id in vesselsToRemove)
            {
                trackedVessels.Remove(id);
                Debug.Log($"[OrbitalDecay] Stopped tracking removed vessel: {id}");
            }
        }

        /// <summary>
        /// Gets all tracked vessels
        /// </summary>
        public Dictionary<string, VesselDecayData> GetAllTrackedVessels()
        {
            return trackedVessels;
        }

        /// <summary>
        /// Resets tracking for a vessel
        /// </summary>
        public void ResetVessel(Vessel vessel)
        {
            if (vessel == null)
                return;

            string vesselId = vessel.id.ToString();

            if (trackedVessels.ContainsKey(vesselId))
            {
                trackedVessels[vesselId] = new VesselDecayData(vesselId, vessel.altitude);
                Debug.Log($"[OrbitalDecay] Reset tracking for: {vessel.vesselName}");
            }
        }

        /// <summary>
        /// Gets total altitude loss percentage
        /// </summary>
        public double GetAltitudeLossPercentage(Vessel vessel)
        {
            VesselDecayData data = GetVesselData(vessel);
            if (data == null || data.initialAltitude < 1.0)
                return 0.0;

            return (data.totalAltitudeLoss / data.initialAltitude) * 100.0;
        }
    }
}
