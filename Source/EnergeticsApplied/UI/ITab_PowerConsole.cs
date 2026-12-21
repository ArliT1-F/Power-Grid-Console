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
    /// </summary>
    public class ITab_PowerConsole : ITab
    {
        private const float HeaderH = 26f;
        private const float TabH = 32f;

        private ConsoleTab tab = ConsoleTab.Overview;
        private readonly Panel_Overview overview = new Panel_Overview();
        private readonly Panel_Devices devices = new Panel_Devices();
        private readonly Panel_Rooms rooms = new Panel_Rooms();
        private readonly Panel_Batteries batteries = new Panel_Batteries();
        private readonly List<TabRecord> tabs = new List<TabRecord>();

        public ITab_PowerConsole()
        {
            size = new Vector2(700f, 520f);
            labelKey = "EA_ITab_Power";
        }

        private Building_PowerManagementConsole Console => SelThing as Building_PowerManagementConsole;

        public override bool IsVisible => Console != null && Console.Faction == Faction.OfPlayer;

        public void SwitchTo(ConsoleTab target) => tab = target;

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

        /// <summary>One line: console state, live balance and alert count, with meaning-only colours.</summary>
        private static void DrawHeader(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, CompPowerNetworkMonitor monitor)
        {
            Color statusColor = snap.Status == ConsoleStatus.Online ? ConsoleTheme.Good : snap.Status == ConsoleStatus.Unpowered ? ConsoleTheme.Warn : ConsoleTheme.Critical;
            float x = r.x;
            x += Part(r, x, "EA_Header_Status".Translate(), ("EA_ConsoleStatus_" + snap.Status).Translate(), statusColor);
            if (snap.IsConnected)
            {
                float net = snap.Stats.NetWatts;
                x += Part(r, x, "EA_Header_Balance".Translate(), PowerFormatting.SignedWatts(net), net < -0.5f ? ConsoleTheme.Critical : ConsoleTheme.Good);
            }
            int alerts = monitor.Alerts.ActiveCount;
            AlertSeverity? worst = monitor.Alerts.HighestActiveSeverity;
            Part(r, x, "EA_Header_AlertsLabel".Translate(), alerts > 0 ? alerts.ToString() : "EA_None".Translate().ToString(),
                alerts > 0 && worst.HasValue ? ConsoleTheme.SeverityColor(worst.Value) : ConsoleTheme.TextDim);
            if (snap.Status == ConsoleStatus.Unpowered)
            {
                Rect warn = new Rect(r.xMax - 260f, r.y, 260f, r.height);
                ConsoleTheme.Label(warn, "EA_Header_ControlsOffline".Translate(), ConsoleTheme.Warn, GameFont.Tiny, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(warn, "EA_State_Unpowered".Translate());
            }
        }

        private static float Part(Rect r, float x, string caption, string value, Color valueColor)
        {
            Text.Font = GameFont.Small;
            float cw = Text.CalcSize(caption + ":").x;
            float vw = Text.CalcSize(value).x;
            ConsoleTheme.Label(new Rect(x, r.y, cw + 2f, r.height), caption + ":", ConsoleTheme.TextDim);
            ConsoleTheme.Label(new Rect(x + cw + 4f, r.y, vw + 2f, r.height), value, valueColor);
            return cw + vw + 26f;
        }
    }
}
