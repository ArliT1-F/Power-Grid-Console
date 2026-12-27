using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    public enum ConsoleTab
    {
        Overview = 0,
        Devices = 1,
        Rooms = 2,
        Batteries = 3
    }

    /// <summary>
    /// The console's "Power" inspect tab. Reads only the console's cached snapshot; while open it asks
    /// for a fresh scan every ~30 game ticks (none while paused, except right after a switch).
    /// Layout: name and status chips on top, vanilla sub-tabs, dense panels, and a one-line summary
    /// at the bottom.
    /// </summary>
    public class ITab_PowerConsole : ITab
    {
        private const float HeaderH = 52f;
        private const float TabH = 32f;
        private const float FooterH = 24f;

        private ConsoleTab tab = ConsoleTab.Overview;
        private readonly Panel_Overview overview = new Panel_Overview();
        private readonly Panel_Devices devices = new Panel_Devices();
        private readonly Panel_Rooms rooms = new Panel_Rooms();
        private readonly Panel_Batteries batteries = new Panel_Batteries();
        private readonly List<TabRecord> tabs = new List<TabRecord>();
        private readonly HashSet<int> windowsAtOpen = new HashSet<int>();

        public ITab_PowerConsole()
        {
            size = new Vector2(700f, 520f);
            labelKey = "EA_ITab_Power";
        }

        private Building_PowerManagementConsole Console => SelThing as Building_PowerManagementConsole;

        public override bool IsVisible => Console != null && Console.Faction == Faction.OfPlayer;

        public void SwitchTo(ConsoleTab target) => tab = target;

        public override void OnOpen()
        {
            base.OnOpen();
            windowsAtOpen.Clear();
            foreach (Window w in Find.WindowStack.Windows) windowsAtOpen.Add(w.ID);
        }

        /// <summary>
        /// Vanilla closes the inspect pane when a main tab opens, but some mods (for example WorkRoles)
        /// open their screens as ordinary windows, which would leave this large tab drawn over them.
        /// Close it as soon as such a screen appears. Tooltips, float menus and dialogs don't count.
        /// </summary>
        public override void TabUpdate()
        {
            base.TabUpdate();
            if (!EnergeticsAppliedMod.Settings.CloseTabForOtherScreens) return;
            IList<Window> windows = Find.WindowStack.Windows;
            for (int i = 0; i < windows.Count; i++)
            {
                Window w = windows[i];
                if (windowsAtOpen.Contains(w.ID)) continue;
                windowsAtOpen.Add(w.ID);
                if (IsOtherScreen(w))
                {
                    CloseTab();
                    return;
                }
            }
        }

        private static bool IsOtherScreen(Window w)
        {
            if (w.layer != WindowLayer.GameUI) return false;
            if (w is ImmediateWindow || w is MainTabWindow_Inspect) return false;
            return w.windowRect.width >= 300f && w.windowRect.height >= 200f;
        }

        protected override void FillTab()
        {
            Building_PowerManagementConsole console = Console;
            CompPowerNetworkMonitor monitor = console?.Monitor;
            if (monitor == null) return;
            int tick = Find.TickManager.TicksGame;
            if (monitor.Snapshot.Tick < 0 || tick - monitor.Snapshot.Tick >= EnergeticsSettings.DashboardRefreshTicks)
                monitor.Refresh(tick, false);
            PowerNetworkSnapshot snap = monitor.Snapshot;

            Rect all = new Rect(0f, 0f, size.x, size.y).ContractedBy(10f);
            DrawHeader(new Rect(all.x, all.y, all.width, HeaderH), console, snap, monitor);

            Rect body = new Rect(all.x, all.y + HeaderH + TabH, all.width, all.height - HeaderH - TabH);
            tabs.Clear();
            AddTab(ConsoleTab.Overview, monitor.Alerts.ActiveCount);
            AddTab(ConsoleTab.Devices, 0);
            AddTab(ConsoleTab.Rooms, 0);
            AddTab(ConsoleTab.Batteries, 0);
            Widgets.DrawMenuSection(body);
            TabDrawer.DrawTabs(body, tabs);
            Rect inner = body.ContractedBy(8f);
            Rect footer = new Rect(inner.x, inner.yMax - FooterH, inner.width, FooterH);
            inner.height -= FooterH + 4f;
            DrawFooter(footer, snap);

            if (!snap.IsConnected)
            {
                // Without a network there is nothing to show but the alert history.
                if (tab == ConsoleTab.Overview) overview.DrawDisconnected(inner, monitor);
                else ConsoleTheme.Empty(inner, "EA_State_NoNetwork".Translate(), "EA_State_NoNetwork_Desc".Translate());
                return;
            }
            switch (tab)
            {
                case ConsoleTab.Overview: overview.Draw(inner, console, snap); break;
                case ConsoleTab.Devices: devices.Draw(inner, console, snap); break;
                case ConsoleTab.Rooms: rooms.Draw(inner, console, snap); break;
                case ConsoleTab.Batteries: batteries.Draw(inner, snap); break;
            }
        }

        private void AddTab(ConsoleTab t, int badge)
        {
            string label = ("EA_Tab_" + t).Translate();
            if (badge > 0) label += " (" + badge + ")";
            ConsoleTab captured = t;
            tabs.Add(new TabRecord(label, () => tab = captured, tab == t));
        }

        /// <summary>Console name with a dim network summary, then a row of solid status chips.</summary>
        private static void DrawHeader(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, CompPowerNetworkMonitor monitor)
        {
            string subtitle = snap.IsConnected
                ? "EA_Header_Subtitle".Translate(snap.Stats.DeviceCount.Named("COUNT")).ToString()
                : "EA_Header_SubtitleNoNetwork".Translate().ToString();
            ConsoleTheme.Title(new Rect(r.x, r.y, r.width, 28f), console.LabelCap, subtitle);

            float y = r.y + 30f, h = 20f, x = r.x;
            Color statusFill = snap.Status == ConsoleStatus.Online ? ConsoleTheme.ChipGood
                : snap.Status == ConsoleStatus.Unpowered ? ConsoleTheme.ChipWarn : ConsoleTheme.ChipCritical;
            x += ConsoleTheme.Chip(x, y, h, ("EA_ConsoleStatus_" + snap.Status).Translate(), statusFill,
                snap.Status == ConsoleStatus.Unpowered ? "EA_State_Unpowered".Translate().ToString() : null) + 4f;
            if (snap.IsConnected)
            {
                float net = snap.Stats.NetWatts;
                bool deficit = net < -0.5f;
                string bal = (deficit ? "EA_Chip_Deficit" : "EA_Chip_Surplus").Translate(PowerFormatting.Watts(Mathf.Abs(net)).Named("WATTS"));
                x += ConsoleTheme.Chip(x, y, h, bal, deficit ? ConsoleTheme.ChipCritical : ConsoleTheme.ChipGood) + 4f;
                float? frac = snap.Stats.StorageFraction;
                if (frac.HasValue)
                {
                    EnergeticsSettings set = EnergeticsAppliedMod.Settings;
                    Color fill = frac.Value < set.CriticalBatteryPercent / 100f ? ConsoleTheme.ChipCritical
                        : frac.Value < set.LowBatteryPercent / 100f ? ConsoleTheme.ChipWarn : ConsoleTheme.ChipNeutral;
                    x += ConsoleTheme.Chip(x, y, h, "EA_Chip_Batteries".Translate(PowerFormatting.Percent(frac.Value).Named("PERCENT")), fill) + 4f;
                }
            }
            int alerts = monitor.Alerts.ActiveCount;
            AlertSeverity? worst = monitor.Alerts.HighestActiveSeverity;
            Color alertFill = alerts == 0 || !worst.HasValue ? ConsoleTheme.ChipNeutral
                : worst.Value == AlertSeverity.Critical ? ConsoleTheme.ChipCritical
                : worst.Value == AlertSeverity.Warning ? ConsoleTheme.ChipWarn : ConsoleTheme.ChipNeutral;
            ConsoleTheme.Chip(x, y, h, alerts == 0 ? "EA_Chip_NoAlerts".Translate().ToString() : "EA_Chip_Alerts".Translate(alerts.Named("COUNT")).ToString(), alertFill);
        }

        /// <summary>One plain sentence about where the network is heading, like the pane's activity line.</summary>
        private static void DrawFooter(Rect r, PowerNetworkSnapshot snap)
        {
            Widgets.DrawBoxSolid(new Rect(r.x, r.y, r.width, 1f), ConsoleTheme.Divider);
            ConsoleTheme.Label(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, r.height - 2f), FooterText(snap), ConsoleTheme.TextDim);
        }

        private static string FooterText(PowerNetworkSnapshot snap)
        {
            if (!snap.IsConnected) return "EA_Footer_Disconnected".Translate();
            if (snap.Status == ConsoleStatus.Unpowered) return "EA_Footer_Unpowered".Translate();
            PowerNetworkStatistics s = snap.Stats;
            float net = s.NetWatts;
            if (net < -0.5f)
            {
                string deficit = PowerFormatting.Watts(-net);
                if (s.StoredWattDays <= 0.01f) return "EA_Footer_DrainingNoStorage".Translate(deficit.Named("WATTS"));
                int ticks = Mathf.RoundToInt(s.StoredWattDays / -net * GenDate.TicksPerDay);
                return "EA_Footer_Draining".Translate(deficit.Named("WATTS"), ticks.ToStringTicksToPeriod().Named("TIME"));
            }
            if (net > 0.5f) return "EA_Footer_Surplus".Translate(PowerFormatting.Watts(net).Named("WATTS"));
            return "EA_Footer_Balanced".Translate();
        }
    }
}
