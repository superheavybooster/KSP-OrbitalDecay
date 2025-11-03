using System;
using UnityEngine;

namespace OrbitalDecay
{
    public class DecayUI
    {
        private Rect windowPosition = new Rect(20, 100, 400, 300);
        private bool showWindow = false;
        private bool showSettingsWindow = false;
        private Rect settingsWindowPosition = new Rect(440, 100, 350, 500);
        private int windowId = GUIUtility.GetControlID(FocusType.Passive);
        private int settingsWindowId = GUIUtility.GetControlID(FocusType.Passive);
        
        private Vector2 scrollPosition = Vector2.zero;
        
        private SolarCycleManager solarCycleManager;
        private VesselDecayTracker vesselTracker;
        
        public DecayUI(SolarCycleManager solarManager, VesselDecayTracker tracker)
        {
            solarCycleManager = solarManager;
            vesselTracker = tracker;
        }
        
        public void ToggleWindow()
        {
            showWindow = !showWindow;
        }
        
        public void ToggleSettingsWindow()
        {
            showSettingsWindow = !showSettingsWindow;
        }
        
        public void OnGUI()
        {
            if (showWindow)
            {
                GUI.skin = HighLogic.Skin;
                windowPosition = GUILayout.Window(windowId, windowPosition, DrawMainWindow, "Orbital Decay Monitor", GUILayout.Width(400));
            }
            
            if (showSettingsWindow)
            {
                GUI.skin = HighLogic.Skin;
                settingsWindowPosition = GUILayout.Window(settingsWindowId, settingsWindowPosition, DrawSettingsWindow, "Orbital Decay Settings", GUILayout.Width(350));
            }
            
            // Always show flight info if enabled
            if (Settings.ShowDecayInfo && FlightGlobals.ActiveVessel != null)
            {
                DrawFlightInfo();
            }
        }
        
        private void DrawMainWindow(int windowID)
        {
            GUILayout.BeginVertical();
            
            // Solar cycle info
            GUILayout.Label("<b>Solar Cycle Status</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"Phase: {solarCycleManager.GetCurrentPhase()}");
            GUILayout.Label($"Activity Multiplier: {solarCycleManager.GetSolarActivityMultiplier():F2}x");
            GUILayout.Label($"Cycle Progress: {solarCycleManager.GetCycleProgress():F1}%");
            GUILayout.Label($"Days to Solar Max: {solarCycleManager.GetDaysUntilSolarMax():F0}");
            
            GUILayout.Space(10);
            
            // Active vessel info
            if (FlightGlobals.ActiveVessel != null)
            {
                Vessel vessel = FlightGlobals.ActiveVessel;
                float solarMult = solarCycleManager.GetSolarActivityMultiplier();
                
                GUILayout.Label("<b>Active Vessel</b>", new GUIStyle(GUI.skin.label) { richText = true });
                GUILayout.Label($"Name: {vessel.vesselName}");
                GUILayout.Label($"Altitude: {vessel.altitude / 1000.0:F1} km");
                
                double decayTime = DecayCalculator.EstimateDecayTime(vessel, solarMult);
                if (double.IsInfinity(decayTime))
                {
                    GUILayout.Label("Decay Time: No decay (stable orbit)");
                }
                else
                {
                    GUILayout.Label($"Decay Time: {decayTime:F1} days");
                    
                    // Color code warning
                    if (decayTime < Settings.WarningThresholdDays)
                    {
                        GUILayout.Label("<color=red><b>⚠ WARNING: IMMINENT DECAY</b></color>", new GUIStyle(GUI.skin.label) { richText = true });
                    }
                }
                
                // Station-keeping ΔV
                double deltaV30 = DecayCalculator.CalculateStationKeepingDeltaV(vessel, solarMult, 30);
                GUILayout.Label($"Station-keeping ΔV (30 days): {deltaV30:F2} m/s");
                
                // Altitude loss
                double altLossPercent = vesselTracker.GetAltitudeLossPercentage(vessel);
                GUILayout.Label($"Total Altitude Loss: {altLossPercent:F3}%");
            }
            
            GUILayout.Space(10);
            
            // Buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Settings"))
            {
                ToggleSettingsWindow();
            }
            if (GUILayout.Button("Close"))
            {
                showWindow = false;
            }
            GUILayout.EndHorizontal();
            
            GUILayout.EndVertical();
            
            GUI.DragWindow();
        }
        
        private void DrawSettingsWindow(int windowID)
        {
            scrollPosition = GUILayout.BeginScrollView(scrollPosition);
            GUILayout.BeginVertical();
            
            // General settings
            GUILayout.Label("<b>General Settings</b>", new GUIStyle(GUI.skin.label) { richText = true });
            Settings.EnableDecay = GUILayout.Toggle(Settings.EnableDecay, "Enable Orbital Decay");
            
            GUILayout.Label($"Decay Cutoff Altitude: {Settings.DecayCutoffAltitude / 1000:F0} km");
            Settings.DecayCutoffAltitude = GUILayout.HorizontalSlider(Settings.DecayCutoffAltitude, 1000000f, 5000000f) ;
            
            GUILayout.Label($"Base Decay Multiplier: {Settings.BaseDecayMultiplier:F2}x");
            Settings.BaseDecayMultiplier = GUILayout.HorizontalSlider(Settings.BaseDecayMultiplier, 0.1f, 5.0f);
            
            GUILayout.Space(10);
            
            // Solar cycle settings
            GUILayout.Label("<b>Solar Cycle Settings</b>", new GUIStyle(GUI.skin.label) { richText = true });
            Settings.EnableSolarCycle = GUILayout.Toggle(Settings.EnableSolarCycle, "Enable Solar Cycle");
            
            GUILayout.Label($"Solar Cycle Length: {Settings.SolarCycleLength:F0} days");
            Settings.SolarCycleLength = GUILayout.HorizontalSlider(Settings.SolarCycleLength, 100f, 1000f);
            
            GUILayout.Label($"Solar Max Multiplier: {Settings.SolarMaxMultiplier:F2}x");
            Settings.SolarMaxMultiplier = GUILayout.HorizontalSlider(Settings.SolarMaxMultiplier, 1.0f, 5.0f);
            
            GUILayout.Label($"Solar Min Multiplier: {Settings.SolarMinMultiplier:F2}x");
            Settings.SolarMinMultiplier = GUILayout.HorizontalSlider(Settings.SolarMinMultiplier, 0.1f, 1.0f);
            
            GUILayout.Space(10);
            
            // UI settings
            GUILayout.Label("<b>UI Settings</b>", new GUIStyle(GUI.skin.label) { richText = true });
            Settings.ShowDecayInfo = GUILayout.Toggle(Settings.ShowDecayInfo, "Show Flight Decay Info");
            Settings.ShowWarnings = GUILayout.Toggle(Settings.ShowWarnings, "Show Decay Warnings");
            
            GUILayout.Label($"Warning Threshold: {Settings.WarningThresholdDays:F0} days");
            Settings.WarningThresholdDays = GUILayout.HorizontalSlider(Settings.WarningThresholdDays, 1f, 100f);
            
            GUILayout.Space(10);
            
            // Station-keeping settings
            GUILayout.Label("<b>Station-keeping Settings</b>", new GUIStyle(GUI.skin.label) { richText = true });
            Settings.EnableAutoStationKeeping = GUILayout.Toggle(Settings.EnableAutoStationKeeping, "Enable Auto Station-keeping (Coming Soon)");
            
            GUILayout.Space(10);
            
            // Exemptions
            GUILayout.Label("<b>Exemptions</b>", new GUIStyle(GUI.skin.label) { richText = true });
            Settings.ExemptLandedVessels = GUILayout.Toggle(Settings.ExemptLandedVessels, "Exempt Landed Vessels");
            Settings.ExemptSplashedVessels = GUILayout.Toggle(Settings.ExemptSplashedVessels, "Exempt Splashed Vessels");
            
            GUILayout.Space(10);
            
            // Save/Reset buttons
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Settings"))
            {
                Settings.Save();
                ScreenMessages.PostScreenMessage("Orbital Decay settings saved!", 3f, ScreenMessageStyle.UPPER_CENTER);
            }
            if (GUILayout.Button("Close"))
            {
                showSettingsWindow = false;
            }
            GUILayout.EndHorizontal();
            
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            
            GUI.DragWindow();
        }
        
        private void DrawFlightInfo()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.altitude >= Settings.DecayCutoffAltitude)
                return;
            
            float solarMult = solarCycleManager.GetSolarActivityMultiplier();
            double decayTime = DecayCalculator.EstimateDecayTime(vessel, solarMult);
            
            if (double.IsInfinity(decayTime))
                return;
            
            // Top-left info display
            GUI.skin = HighLogic.Skin;
            GUILayout.BeginArea(new Rect(10, 50, 300, 100));
            GUILayout.BeginVertical(GUI.skin.box);
            
            GUILayout.Label("<b>Orbital Decay</b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label($"Time to Decay: {decayTime:F1} days");
            GUILayout.Label($"Solar Activity: {solarMult:F2}x");
            
            if (decayTime < Settings.WarningThresholdDays)
            {
                GUILayout.Label("<color=red><b>⚠ WARNING</b></color>", new GUIStyle(GUI.skin.label) { richText = true });
            }
            
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
        
        public bool IsShowingWindow()
        {
            return showWindow || showSettingsWindow;
        }
    }
}
