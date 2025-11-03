using System;
using UnityEngine;

namespace OrbitalDecay
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class OrbitalDecayFlight : MonoBehaviour
    {
        private SolarCycleManager solarCycleManager;
        private VesselDecayTracker vesselTracker;
        private DecayUI decayUI;

        private double lastUpdateTime;
        private double lastCleanupTime;
        private const double UPDATE_INTERVAL = 1.0; // Update every second
        private const double CLEANUP_INTERVAL = 60.0; // Cleanup every minute

        void Start()
        {
            Debug.Log("[OrbitalDecay] Flight plugin initialized!");

            // Load settings
            Settings.Load();

            // Initialize managers
            solarCycleManager = new SolarCycleManager();
            vesselTracker = new VesselDecayTracker();
            decayUI = new DecayUI(solarCycleManager, vesselTracker);

            lastUpdateTime = Planetarium.GetUniversalTime();
            lastCleanupTime = Planetarium.GetUniversalTime();

            // Show welcome message
            ScreenMessages.PostScreenMessage("Orbital Decay System Active", 3f, ScreenMessageStyle.UPPER_CENTER);
        }

        void Update()
        {
            // Handle UI toggle (Alt+D)
            if (Input.GetKey(KeyCode.LeftAlt) && Input.GetKeyDown(KeyCode.D))
            {
                decayUI.ToggleWindow();
            }

            // Handle settings toggle (Alt+Shift+D)
            if (Input.GetKey(KeyCode.LeftAlt) && Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.D))
            {
                decayUI.ToggleSettingsWindow();
            }
        }

        void FixedUpdate()
        {
            if (!Settings.EnableDecay)
                return;

            double currentTime = Planetarium.GetUniversalTime();

            // Update solar cycle
            solarCycleManager.Update();

            // Update decay for all loaded vessels
            if (currentTime - lastUpdateTime >= UPDATE_INTERVAL)
            {
                UpdateAllVessels();
                lastUpdateTime = currentTime;
            }

            // Periodic cleanup
            if (currentTime - lastCleanupTime >= CLEANUP_INTERVAL)
            {
                vesselTracker.CleanupOldVessels();
                lastCleanupTime = currentTime;
            }
        }

        void UpdateAllVessels()
        {
            float solarMultiplier = solarCycleManager.GetSolarActivityMultiplier();

            foreach (Vessel vessel in FlightGlobals.Vessels)
            {
                if (vessel == null || vessel.orbit == null)
                    continue;

                // Skip vessels above decay cutoff
                if (vessel.altitude >= Settings.DecayCutoffAltitude)
                    continue;

                // Track vessel
                vesselTracker.TrackVessel(vessel);

                // Calculate and apply decay force
                Vector3d decayForce = DecayCalculator.CalculateDecayForce(vessel, solarMultiplier);

                if (decayForce.magnitude > 0.0001)
                {
                    // Apply force to vessel's orbit
                    ApplyDecayForce(vessel, decayForce);

                    // Check for warnings
                    double estimatedDecayTime = DecayCalculator.EstimateDecayTime(vessel, solarMultiplier);
                    if (vesselTracker.ShouldWarnVessel(vessel, estimatedDecayTime))
                    {
                        ShowDecayWarning(vessel, estimatedDecayTime);
                        vesselTracker.MarkVesselWarned(vessel);
                    }
                }
            }
        }

        void ApplyDecayForce(Vessel vessel, Vector3d force)
        {
            if (vessel == null || vessel.orbit == null)
                return;

            // Convert force to orbital velocity change
            double deltaV = (force.magnitude / vessel.totalMass) * TimeWarp.fixedDeltaTime;

            // Apply velocity change in the direction of the force
            Vector3d velocityChange = force.normalized * deltaV;

            // Update orbital velocity
            vessel.orbit.UpdateFromStateVectors(
                vessel.orbit.pos,
                vessel.orbit.vel + velocityChange,
                vessel.orbit.referenceBody,
                Planetarium.GetUniversalTime()
            );

            // Recalculate orbit parameters
            vessel.orbit.Init();
            vessel.orbit.UpdateFromUT(Planetarium.GetUniversalTime());
        }

        void ShowDecayWarning(Vessel vessel, double daysUntilDecay)
        {
            string message = $"⚠ {vessel.vesselName}: Orbit will decay in {daysUntilDecay:F1} days!";
            ScreenMessages.PostScreenMessage(message, 5f, ScreenMessageStyle.UPPER_CENTER);
            Debug.LogWarning($"[OrbitalDecay] {message}");
        }

        void OnGUI()
        {
            decayUI.OnGUI();
        }

        void OnDestroy()
        {
            Settings.Save();
            Debug.Log("[OrbitalDecay] Flight plugin destroyed, settings saved");
        }
    }

    // Space Center addon for managing decay in background
    [KSPAddon(KSPAddon.Startup.SpaceCentre, false)]
    public class OrbitalDecaySpaceCenter : MonoBehaviour
    {
        private SolarCycleManager solarCycleManager;

        void Start()
        {
            Debug.Log("[OrbitalDecay] Space Center plugin initialized!");
            Settings.Load();
            solarCycleManager = new SolarCycleManager();
        }

        void FixedUpdate()
        {
            if (!Settings.EnableDecay)
                return;

            // Update solar cycle even when not in flight
            solarCycleManager.Update();
        }
    }

    // Tracking Station addon
    [KSPAddon(KSPAddon.Startup.TrackingStation, false)]
    public class OrbitalDecayTracking : MonoBehaviour
    {
        private SolarCycleManager solarCycleManager;
        private VesselDecayTracker vesselTracker;

        void Start()
        {
            Debug.Log("[OrbitalDecay] Tracking Station plugin initialized!");
            Settings.Load();
            solarCycleManager = new SolarCycleManager();
            vesselTracker = new VesselDecayTracker();
        }

        void FixedUpdate()
        {
            if (!Settings.EnableDecay)
                return;

            solarCycleManager.Update();

            // Track all vessels for decay estimates
            foreach (Vessel vessel in FlightGlobals.Vessels)
            {
                if (vessel != null && vessel.orbit != null)
                {
                    vesselTracker.TrackVessel(vessel);
                }
            }
        }
    }
}
