using Verse;

namespace EnergeticsApplied
{
    /// <summary>Global, persisted preferences. Never holds runtime game objects.</summary>
    public sealed class EnergeticsSettings : ModSettings
    {
        public const int MinMonitoringInterval = 30;
        public const int MaxMonitoringInterval = 600;
        public const int DashboardRefreshTicks = 30;

        public bool AlertsEnabled = true;
        public int LowBatteryPercent = 30;
        public int CriticalBatteryPercent = 10;
        public bool DeficitWarningsEnabled = true;
        /// <summary>How long a deficit or generation shortfall must persist before it is reported.</summary>
        public int DeficitSustainTicks = 600;
        public bool RecoveryNotificationsEnabled = true;
        public bool ShowNonControllableDevices = true;
        public DeviceGrouping DefaultGrouping = DeviceGrouping.Category;
        public int MonitoringIntervalTicks = 60;
        /// <summary>Close the Power tab when another mod opens a full screen as a plain window.</summary>
        public bool CloseTabForOtherScreens = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref AlertsEnabled, "alertsEnabled", true);
            Scribe_Values.Look(ref LowBatteryPercent, "lowBatteryPercent", 30);
            Scribe_Values.Look(ref CriticalBatteryPercent, "criticalBatteryPercent", 10);
            Scribe_Values.Look(ref DeficitWarningsEnabled, "deficitWarningsEnabled", true);
            Scribe_Values.Look(ref DeficitSustainTicks, "deficitSustainTicks", 600);
            Scribe_Values.Look(ref RecoveryNotificationsEnabled, "recoveryNotificationsEnabled", true);
            Scribe_Values.Look(ref ShowNonControllableDevices, "showNonControllableDevices", true);
            Scribe_Values.Look(ref DefaultGrouping, "defaultGrouping", DeviceGrouping.Category);
            Scribe_Values.Look(ref MonitoringIntervalTicks, "monitoringIntervalTicks", 60);
            Scribe_Values.Look(ref CloseTabForOtherScreens, "closeTabForOtherScreens", true);
            if (Scribe.mode == LoadSaveMode.PostLoadInit || Scribe.mode == LoadSaveMode.LoadingVars) Normalize();
        }

        /// <summary>Clamps values so a hand-edited or old config can never break monitoring.</summary>
        public void Normalize()
        {
            MonitoringIntervalTicks = Clamp(MonitoringIntervalTicks, MinMonitoringInterval, MaxMonitoringInterval);
            CriticalBatteryPercent = Clamp(CriticalBatteryPercent, 1, 95);
            LowBatteryPercent = Clamp(LowBatteryPercent, CriticalBatteryPercent + 1, 99);
            DeficitSustainTicks = Clamp(DeficitSustainTicks, 0, 60000);
            if ((int)DefaultGrouping < 0 || (int)DefaultGrouping > 2) DefaultGrouping = DeviceGrouping.Category;
        }

        public AlertThresholds ToThresholds()
        {
            return new AlertThresholds
            {
                AlertsEnabled = AlertsEnabled,
                LowBatteryFraction = LowBatteryPercent / 100f,
                CriticalBatteryFraction = CriticalBatteryPercent / 100f,
                DeficitWarningsEnabled = DeficitWarningsEnabled,
                SustainTicks = DeficitSustainTicks
            };
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : v > max ? max : v;
    }
}
