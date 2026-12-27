using System;
using ApexCommon;
using System.Collections.Generic;
using System.Windows.Forms;

namespace ApexPatrol.Configuration
{
    internal sealed class PatrolSettings
    {
        internal bool Enabled { get; private set; }
        internal int TickIntervalMs { get; private set; }
        internal float LowFpsThreshold { get; private set; }
        internal bool EnablePerformanceProtection { get; private set; }
        internal int MaxOwnedEntities { get; private set; }
        internal int MaxRetentionSeconds { get; private set; }
        internal int ReleaseRetries { get; private set; }
        internal bool EnableDistrictPatrol { get; private set; }
        internal int MaxPatrolUnits { get; set; }
        internal int DistrictRefreshSeconds { get; private set; }
        internal int ActivityPercent { get; set; }
        internal bool EnableAmbientPatrols { get; set; }
        internal int PatrolSpawnMinRadius { get; private set; }
        internal int PatrolSpawnMaxRadius { get; private set; }
        internal int PatrolDespawnRadius { get; private set; }
        internal int PatrolSpawnIntervalSeconds { get; private set; }
        internal int PatrolStuckSeconds { get; private set; }
        internal int PatrolCruiseSpeedMph { get; private set; }
        internal string CityVehicle { get; private set; }
        internal string CityOfficer { get; private set; }
        internal string SheriffVehicle { get; private set; }
        internal string SheriffOfficer { get; private set; }
        internal bool EnableAiTrafficStops { get; set; }
        internal int StopIntervalSeconds { get; private set; }
        internal int StopSpeedThresholdMph { get; private set; }
        internal int StopContactSeconds { get; private set; }
        internal int StopWarningChance { get; private set; }
        internal bool EnableCivilianBehavior { get; set; }
        internal int NervousChance { get; private set; }
        internal int ImpairedChance { get; private set; }
        internal int WarrantChance { get; private set; }
        internal int FleeChance { get; private set; }
        internal int HesitationSeconds { get; private set; }
        internal int FleeTimeoutSeconds { get; private set; }
        internal bool EnableAmbientIncidents { get; set; }
        internal int IncidentIntervalSeconds { get; private set; }
        internal int MaxAmbientIncidents { get; private set; }
        internal int IncidentTimeoutSeconds { get; private set; }
        internal int DisturbanceWeight { get; private set; }
        internal int SuspiciousPersonWeight { get; private set; }
        internal int BreakdownWeight { get; private set; }
        internal bool EnableOfficerAssistance { get; set; }
        internal bool EnableExternalBackup { get; set; }
        internal bool NotifyPlayerAssistance { get; private set; }
        internal int PlayerAssistanceRadius { get; private set; }
        internal int AssistanceCooldownSeconds { get; private set; }
        internal int AssistanceTimeoutSeconds { get; private set; }
        internal int DisturbanceBackupChance { get; private set; }
        internal bool EnableEscalation { get; set; }
        internal int SurrenderChance { get; private set; }
        internal bool EnableMedicalAssistance { get; private set; }
        internal int MedicalWaitSeconds { get; private set; }
        internal bool EnableDispatchIntegration { get; private set; }
        internal bool EnableRadioAwareness { get; private set; }
        internal bool DeferDuringRadio { get; set; }

        internal bool RespectLspdfrPursuits { get; private set; }
        internal int PursuitResumeSeconds { get; private set; }
        internal bool EnablePersistentRecords { get; private set; }
        internal int MaxEncounterRecords { get; private set; }
        internal int BoloLifetimeHours { get; private set; }
        internal int BoloReturnChance { get; private set; }
        internal bool EnableManagementMenu { get; private set; }
        internal Keys MenuKey { get; private set; }
        internal Keys MenuModifier { get; private set; }
        internal int[] MenuButtons { get; private set; }

        internal void SaveMenuSettings()
        {
            var ini = IniHelper.OpenOrCreate("Plugins/LSPDFR/ApexPatrol/ApexPatrol.ini");
            ini.Write("AmbientPatrols", "Enabled", EnableAmbientPatrols);
            ini.Write("AiTrafficStops", "Enabled", EnableAiTrafficStops);
            ini.Write("AmbientIncidents", "Enabled", EnableAmbientIncidents);
            ini.Write("OfficerAssistance", "Enabled", EnableOfficerAssistance);
            ini.Write("CivilianBehavior", "Enabled", EnableCivilianBehavior);
            ini.Write("Escalation", "Enabled", EnableEscalation);
            ini.Write("OfficerAssistance", "ExternalBackup", EnableExternalBackup);
            ini.Write("Integrations", "SuppressDuringRadio", DeferDuringRadio);
            ini.Write("Patrol", "ActivityPercent", ActivityPercent);
            ini.Write("Patrol", "MaxPatrolUnits", MaxPatrolUnits);
        }

        internal static PatrolSettings Load()
        {
            var ini = IniHelper.OpenOrCreate("Plugins/LSPDFR/ApexPatrol/ApexPatrol.ini");
            float fps = ini.ReadSingle("Performance", "LowFpsThreshold", 26f);
            if (float.IsNaN(fps) || float.IsInfinity(fps)) fps = 26f;
            int minRadius = Math.Max(90, Math.Min(250, ini.ReadInt32("AmbientPatrols", "SpawnMinRadius", 130)));
            int maxRadius = Math.Max(minRadius + 30, Math.Min(400, ini.ReadInt32("AmbientPatrols", "SpawnMaxRadius", 230)));
            var bindings = new Dictionary<string, string>
            {
                ["Key"] = ini.ReadString("Menu", "Key", "F10"),
                ["Modifier"] = ini.ReadString("Menu", "Modifier", "Left Ctrl")
            };
            int[] menuButtons;
            if (!FriendlyController.TryParseChord(ini.ReadString("Menu", "Button", "RB + DPadDown"), out menuButtons))
                FriendlyController.TryParseChord("RB + DPadDown", out menuButtons);
            return new PatrolSettings
            {
                Enabled = ini.ReadBoolean("General", "Enabled", true),
                TickIntervalMs = Math.Max(250, Math.Min(5000, ini.ReadInt32("Performance", "TickIntervalMs", 1000))),
                EnablePerformanceProtection = ini.ReadBoolean("Performance", "EnablePerformanceProtection", true),
                LowFpsThreshold = Math.Max(10f, Math.Min(60f, fps)),
                MaxOwnedEntities = Math.Max(2, Math.Min(64, ini.ReadInt32("Lifecycle", "MaxOwnedEntities", 24))),
                MaxRetentionSeconds = Math.Max(30, Math.Min(3600, ini.ReadInt32("Lifecycle", "MaxRetentionSeconds", 600))),
                ReleaseRetries = Math.Max(1, Math.Min(5, ini.ReadInt32("Lifecycle", "ReleaseRetries", 3))),
                EnableDistrictPatrol = ini.ReadBoolean("Patrol", "EnableDistrictPatrol", true),
                MaxPatrolUnits = Math.Max(0, Math.Min(12, ini.ReadInt32("Patrol", "MaxPatrolUnits", 4))),
                DistrictRefreshSeconds = Math.Max(1, Math.Min(30, ini.ReadInt32("Patrol", "DistrictRefreshSeconds", 3))),
                ActivityPercent = Math.Max(0, Math.Min(200, ini.ReadInt32("Patrol", "ActivityPercent", 100))),
                EnableAmbientPatrols = ini.ReadBoolean("AmbientPatrols", "Enabled", true),
                PatrolSpawnMinRadius = minRadius,
                PatrolSpawnMaxRadius = maxRadius,
                PatrolDespawnRadius = Math.Max(maxRadius + 100, Math.Min(1000, ini.ReadInt32("AmbientPatrols", "DespawnRadius", 450))),
                PatrolSpawnIntervalSeconds = Math.Max(5, Math.Min(120, ini.ReadInt32("AmbientPatrols", "SpawnIntervalSeconds", 15))),
                PatrolStuckSeconds = Math.Max(30, Math.Min(180, ini.ReadInt32("AmbientPatrols", "StuckSeconds", 60))),
                PatrolCruiseSpeedMph = Math.Max(10, Math.Min(45, ini.ReadInt32("AmbientPatrols", "CruiseSpeedMph", 25))),
                CityVehicle = ReadModel(ini.ReadString("AmbientPatrols", "CityVehicle", "police"), "police"),
                CityOfficer = ReadModel(ini.ReadString("AmbientPatrols", "CityOfficer", "s_m_y_cop_01"), "s_m_y_cop_01"),
                SheriffVehicle = ReadModel(ini.ReadString("AmbientPatrols", "SheriffVehicle", "sheriff"), "sheriff"),
                SheriffOfficer = ReadModel(ini.ReadString("AmbientPatrols", "SheriffOfficer", "s_m_y_sheriff_01"), "s_m_y_sheriff_01"),
                EnableAiTrafficStops = ini.ReadBoolean("AiTrafficStops", "Enabled", true),
                StopIntervalSeconds = Math.Max(30, Math.Min(600, ini.ReadInt32("AiTrafficStops", "IntervalSeconds", 90))),
                StopSpeedThresholdMph = Math.Max(25, Math.Min(55, ini.ReadInt32("AiTrafficStops", "SpeedThresholdMph", 32))),
                StopContactSeconds = Math.Max(5, Math.Min(45, ini.ReadInt32("AiTrafficStops", "ContactSeconds", 12))),
                StopWarningChance = Math.Max(0, Math.Min(100, ini.ReadInt32("AiTrafficStops", "WarningChance", 65))),
                EnableCivilianBehavior = ini.ReadBoolean("CivilianBehavior", "Enabled", true),
                NervousChance = Math.Max(0, Math.Min(100, ini.ReadInt32("CivilianBehavior", "NervousChance", 25))),
                ImpairedChance = Math.Max(0, Math.Min(100, ini.ReadInt32("CivilianBehavior", "ImpairedChance", 8))),
                WarrantChance = Math.Max(0, Math.Min(100, ini.ReadInt32("CivilianBehavior", "WarrantChance", 6))),
                FleeChance = Math.Max(0, Math.Min(100, ini.ReadInt32("CivilianBehavior", "FleeChance", 5))),
                HesitationSeconds = Math.Max(2, Math.Min(15, ini.ReadInt32("CivilianBehavior", "HesitationSeconds", 6))),
                FleeTimeoutSeconds = Math.Max(10, Math.Min(60, ini.ReadInt32("CivilianBehavior", "FleeTimeoutSeconds", 25))),
                EnableAmbientIncidents = ini.ReadBoolean("AmbientIncidents", "Enabled", true),
                IncidentIntervalSeconds = Math.Max(30, Math.Min(600, ini.ReadInt32("AmbientIncidents", "IntervalSeconds", 120))),
                MaxAmbientIncidents = Math.Max(1, Math.Min(3, ini.ReadInt32("AmbientIncidents", "MaxActiveIncidents", 1))),
                IncidentTimeoutSeconds = Math.Max(90, Math.Min(300, ini.ReadInt32("AmbientIncidents", "TimeoutSeconds", 180))),
                DisturbanceWeight = Math.Max(0, Math.Min(100, ini.ReadInt32("AmbientIncidents", "DisturbanceWeight", 45))),
                SuspiciousPersonWeight = Math.Max(0, Math.Min(100, ini.ReadInt32("AmbientIncidents", "SuspiciousPersonWeight", 35))),
                BreakdownWeight = Math.Max(0, Math.Min(100, ini.ReadInt32("AmbientIncidents", "BreakdownWeight", 45))),
                EnableOfficerAssistance = ini.ReadBoolean("OfficerAssistance", "Enabled", true),
                EnableExternalBackup = ini.ReadBoolean("OfficerAssistance", "ExternalBackup", false),
                NotifyPlayerAssistance = ini.ReadBoolean("OfficerAssistance", "NotifyPlayer", true),
                PlayerAssistanceRadius = Math.Max(25, Math.Min(100, ini.ReadInt32("OfficerAssistance", "PlayerRadius", 75))),
                AssistanceCooldownSeconds = Math.Max(30, Math.Min(600, ini.ReadInt32("OfficerAssistance", "CooldownSeconds", 90))),
                AssistanceTimeoutSeconds = Math.Max(15, Math.Min(90, ini.ReadInt32("OfficerAssistance", "TimeoutSeconds", 45))),
                DisturbanceBackupChance = Math.Max(0, Math.Min(100, ini.ReadInt32("OfficerAssistance", "DisturbanceBackupChance", 25))),
                EnableEscalation = ini.ReadBoolean("Escalation", "Enabled", true),
                SurrenderChance = Math.Max(0, Math.Min(100, ini.ReadInt32("Escalation", "SurrenderChance", 55))),
                EnableMedicalAssistance = ini.ReadBoolean("Escalation", "MedicalAssistance", true),
                MedicalWaitSeconds = Math.Max(10, Math.Min(45, ini.ReadInt32("Escalation", "MedicalWaitSeconds", 20))),
                EnableDispatchIntegration = ini.ReadBoolean("Integrations", "Enabled", true),
                EnableRadioAwareness = ini.ReadBoolean("Integrations", "RadioAwareness", true),
                DeferDuringRadio = ini.ReadBoolean("Integrations", "SuppressDuringRadio", true),
                EnableManagementMenu = ini.ReadBoolean("Menu", "Enabled", true),
                MenuKey = FriendlyInput.Key(bindings, "Key", Keys.F10),
                MenuModifier = FriendlyInput.Key(bindings, "Modifier", Keys.LControlKey),
                MenuButtons = menuButtons,
                EnablePersistentRecords = ini.ReadBoolean("Records", "Enabled", true),
                MaxEncounterRecords = Math.Max(50, Math.Min(1000, ini.ReadInt32("Records", "MaxEncounterRecords", 250))),
                BoloLifetimeHours = Math.Max(1, Math.Min(168, ini.ReadInt32("Records", "BoloLifetimeHours", 24))),
                BoloReturnChance = Math.Max(0, Math.Min(100, ini.ReadInt32("Records", "BoloReturnChance", 20))),
                RespectLspdfrPursuits = ini.ReadBoolean("TacticsCompatibility", "RespectLspdfrPursuits", true),
                PursuitResumeSeconds = Math.Max(0, Math.Min(120, ini.ReadInt32("TacticsCompatibility", "ResumeDelaySeconds", 15)))
            };
        }

        private static string ReadModel(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }
    }
}
