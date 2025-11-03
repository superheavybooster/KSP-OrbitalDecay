using System;
using System.IO;
using UnityEngine;

namespace OrbitalDecay
{
    public class Settings
    {
        // Decay parameters
        public static float DecayCutoffAltitude = 3000000f; // 3000km in meters
        public static float BaseDecayMultiplier = 1.0f;
        public static bool EnableDecay = true;

        // Solar cycle parameters
        public static bool EnableSolarCycle = true;
        public static float SolarCycleLength = 426f; // Days (11 Earth years ≈ 426 Kerbin days)
        public static float SolarMaxMultiplier = 2.5f; // Decay multiplier at solar maximum
        public static float SolarMinMultiplier = 0.5f; // Decay multiplier at solar minimum

        // UI settings
        public static bool ShowDecayInfo = true;
        public static bool ShowWarnings = true;
        public static float WarningThresholdDays = 30f; // Warn if decay in less than X days

        // Station-keeping
        public static bool EnableAutoStationKeeping = false;
        public static float StationKeepingThreshold = 0.01f; // Activate at 1% altitude loss

        // Exemptions
        public static bool ExemptLandedVessels = true;
        public static bool ExemptSplashedVessels = true;

        private const string CONFIG_FILE = "OrbitalDecaySettings.cfg";

        public static void Load()
        {
            ConfigNode config = ConfigNode.Load(GetConfigPath()) ?? new ConfigNode();
            ConfigNode settings = config.GetNode("ORBITAL_DECAY_SETTINGS") ?? new ConfigNode("ORBITAL_DECAY_SETTINGS");

            DecayCutoffAltitude = GetFloat(settings, "DecayCutoffAltitude", 3000000f);
            BaseDecayMultiplier = GetFloat(settings, "BaseDecayMultiplier", 1.0f);
            EnableDecay = GetBool(settings, "EnableDecay", true);

            EnableSolarCycle = GetBool(settings, "EnableSolarCycle", true);
            SolarCycleLength = GetFloat(settings, "SolarCycleLength", 426f);
            SolarMaxMultiplier = GetFloat(settings, "SolarMaxMultiplier", 2.5f);
            SolarMinMultiplier = GetFloat(settings, "SolarMinMultiplier", 0.5f);

            ShowDecayInfo = GetBool(settings, "ShowDecayInfo", true);
            ShowWarnings = GetBool(settings, "ShowWarnings", true);
            WarningThresholdDays = GetFloat(settings, "WarningThresholdDays", 30f);

            EnableAutoStationKeeping = GetBool(settings, "EnableAutoStationKeeping", false);
            StationKeepingThreshold = GetFloat(settings, "StationKeepingThreshold", 0.01f);

            ExemptLandedVessels = GetBool(settings, "ExemptLandedVessels", true);
            ExemptSplashedVessels = GetBool(settings, "ExemptSplashedVessels", true);

            Debug.Log("[OrbitalDecay] Settings loaded");
        }

        public static void Save()
        {
            ConfigNode config = new ConfigNode();
            ConfigNode settings = config.AddNode("ORBITAL_DECAY_SETTINGS");

            settings.AddValue("DecayCutoffAltitude", DecayCutoffAltitude);
            settings.AddValue("BaseDecayMultiplier", BaseDecayMultiplier);
            settings.AddValue("EnableDecay", EnableDecay);

            settings.AddValue("EnableSolarCycle", EnableSolarCycle);
            settings.AddValue("SolarCycleLength", SolarCycleLength);
            settings.AddValue("SolarMaxMultiplier", SolarMaxMultiplier);
            settings.AddValue("SolarMinMultiplier", SolarMinMultiplier);

            settings.AddValue("ShowDecayInfo", ShowDecayInfo);
            settings.AddValue("ShowWarnings", ShowWarnings);
            settings.AddValue("WarningThresholdDays", WarningThresholdDays);

            settings.AddValue("EnableAutoStationKeeping", EnableAutoStationKeeping);
            settings.AddValue("StationKeepingThreshold", StationKeepingThreshold);

            settings.AddValue("ExemptLandedVessels", ExemptLandedVessels);
            settings.AddValue("ExemptSplashedVessels", ExemptSplashedVessels);

            config.Save(GetConfigPath());
            Debug.Log("[OrbitalDecay] Settings saved");
        }

        private static string GetConfigPath()
        {
            string pluginDataPath = Path.Combine(KSPUtil.ApplicationRootPath, "GameData", "OrbitalDecay", "PluginData");

            // Create directory if it doesn't exist
            if (!Directory.Exists(pluginDataPath))
                Directory.CreateDirectory(pluginDataPath);

            return Path.Combine(pluginDataPath, CONFIG_FILE);
        }

        private static float GetFloat(ConfigNode node, string key, float defaultValue)
        {
            if (node.HasValue(key))
            {
                float result;
                if (float.TryParse(node.GetValue(key), out result))
                    return result;
            }
            return defaultValue;
        }

        private static bool GetBool(ConfigNode node, string key, bool defaultValue)
        {
            if (node.HasValue(key))
            {
                bool result;
                if (bool.TryParse(node.GetValue(key), out result))
                    return result;
            }
            return defaultValue;
        }
    }
}
