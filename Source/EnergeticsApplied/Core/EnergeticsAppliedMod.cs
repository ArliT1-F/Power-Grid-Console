using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    public sealed class EnergeticsAppliedMod : Mod
    {
        private static EnergeticsSettings settings;
        private Vector2 scroll;

        /// <summary>Never null: falls back to defaults before the mod constructor has run (tests, early load).</summary>
        public static EnergeticsSettings Settings => settings ?? (settings = new EnergeticsSettings());

        public EnergeticsAppliedMod(ModContentPack content) : base(content)
        {
            settings = GetSettings<EnergeticsSettings>();
            settings.Normalize();
        }

        public override string SettingsCategory() => "EA_ModName".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            EnergeticsSettings s = Settings;
            var view = new Rect(0f, 0f, inRect.width - 20f, 520f);
            Widgets.BeginScrollView(inRect, ref scroll, view);
            var list = new Listing_Standard();
            list.Begin(view);

            list.Label("EA_Settings_AlertsHeader".Translate());
            list.CheckboxLabeled("EA_Settings_AlertsEnabled".Translate(), ref s.AlertsEnabled, "EA_Settings_AlertsEnabled_Tip".Translate());
            list.Label("EA_Settings_LowBattery".Translate(s.LowBatteryPercent.Named("VALUE")));
            s.LowBatteryPercent = Mathf.RoundToInt(list.Slider(s.LowBatteryPercent, 2f, 99f));
            list.Label("EA_Settings_CriticalBattery".Translate(s.CriticalBatteryPercent.Named("VALUE")));
            s.CriticalBatteryPercent = Mathf.RoundToInt(list.Slider(s.CriticalBatteryPercent, 1f, 95f));
            list.CheckboxLabeled("EA_Settings_DeficitEnabled".Translate(), ref s.DeficitWarningsEnabled, "EA_Settings_DeficitEnabled_Tip".Translate());
            list.Label("EA_Settings_DeficitSustain".Translate((s.DeficitSustainTicks / 60f).ToString("0").Named("VALUE")));
            s.DeficitSustainTicks = Mathf.RoundToInt(list.Slider(s.DeficitSustainTicks, 0f, 5000f) / 60f) * 60;
            list.CheckboxLabeled("EA_Settings_Recovery".Translate(), ref s.RecoveryNotificationsEnabled, "EA_Settings_Recovery_Tip".Translate());

            list.GapLine();
            list.Label("EA_Settings_DisplayHeader".Translate());
            list.CheckboxLabeled("EA_Settings_ShowNonControllable".Translate(), ref s.ShowNonControllableDevices);
            list.CheckboxLabeled("EA_Settings_CloseForScreens".Translate(), ref s.CloseTabForOtherScreens, "EA_Settings_CloseForScreens_Tip".Translate());
            if (list.ButtonTextLabeled("EA_Settings_Grouping".Translate(), ("EA_Group_" + s.DefaultGrouping).Translate()))
                s.DefaultGrouping = (DeviceGrouping)(((int)s.DefaultGrouping + 1) % 3);

            list.GapLine();
            list.Label("EA_Settings_PerformanceHeader".Translate());
            list.Label("EA_Settings_Interval".Translate(s.MonitoringIntervalTicks.Named("VALUE")));
            s.MonitoringIntervalTicks = Mathf.RoundToInt(list.Slider(s.MonitoringIntervalTicks,
                EnergeticsSettings.MinMonitoringInterval, EnergeticsSettings.MaxMonitoringInterval) / 10f) * 10;

            list.Gap();
            if (list.ButtonText("EA_Settings_Reset".Translate()))
            {
                var d = new EnergeticsSettings();
                s.AlertsEnabled = d.AlertsEnabled; s.LowBatteryPercent = d.LowBatteryPercent;
                s.CriticalBatteryPercent = d.CriticalBatteryPercent; s.DeficitWarningsEnabled = d.DeficitWarningsEnabled;
                s.DeficitSustainTicks = d.DeficitSustainTicks; s.RecoveryNotificationsEnabled = d.RecoveryNotificationsEnabled;
                s.ShowNonControllableDevices = d.ShowNonControllableDevices; s.DefaultGrouping = d.DefaultGrouping;
                s.MonitoringIntervalTicks = d.MonitoringIntervalTicks; s.CloseTabForOtherScreens = d.CloseTabForOtherScreens;
            }
            list.End();
            Widgets.EndScrollView();
            s.Normalize();
        }
    }
}
