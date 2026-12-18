using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    public enum ConsoleTab
    {
        Overview = 0,
        Devices = 1,
        Rooms = 2,
        Batteries = 3,
        Alerts = 4
    }

    /// <summary>
    /// The console dashboard. Reads only the console's cached snapshot; while open it asks for a
    /// fresh scan every ~30 game ticks (no scans while paused, except right after a switch).
    /// Closes itself when its console is destroyed, despawned or leaves the current map.
    /// </summary>
    public sealed class Window_PowerManagement : Window
    {
        private const float HeaderH = 64f;
        private const float TabsH = 36f;

        public readonly Building_PowerManagementConsole Console;
        private ConsoleTab tab = ConsoleTab.Overview;
        private readonly Panel_Overview overview = new Panel_Overview();
        private readonly Panel_Devices devices = new Panel_Devices();
        private readonly Panel_Rooms rooms = new Panel_Rooms();
        private readonly Panel_Batteries batteries = new Panel_Batteries();
        private readonly Panel_Alerts alerts = new Panel_Alerts();

        public Window_PowerManagement(Building_PowerManagementConsole console)
        {
            Console = console;
            doCloseX = true;
            doCloseButton = false;
            draggable = true;
            resizeable = true;
            forcePause = false;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            preventCameraMotion = false;
            doWindowBackground = false;
            drawShadow = true;
        }

        public override Vector2 InitialSize => new Vector2(1060f, 720f);
        protected override float Margin => 0f;

        public void SwitchTo(ConsoleTab target) => tab = target;

        public override void DoWindowContents(Rect inRect)
        {
            if (Console == null || Console.Destroyed || !Console.Spawned || Console.Map != Find.CurrentMap)
            {
                Close(false);
                return;
            }
            CompPowerNetworkMonitor monitor = Console.Monitor;
            if (monitor == null)
            {
                Close(false);
                return;
            }
            int tick = Find.TickManager.TicksGame;
            if (monitor.Snapshot.Tick < 0 || tick - monitor.Snapshot.Tick >= EnergeticsSettings.DashboardRefreshTicks)
                monitor.Refresh(tick, false);
            PowerNetworkSnapshot snap = monitor.Snapshot;

            ConsoleTheme.Fill(inRect, ConsoleTheme.Background);
            ConsoleTheme.Outline(inRect, ConsoleTheme.Border);
            DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, HeaderH), snap, monitor);
            DrawTabs(new Rect(inRect.x + ConsoleTheme.Pad, inRect.y + HeaderH, inRect.width - ConsoleTheme.Pad * 2, TabsH), monitor);

            var body = new Rect(inRect.x + ConsoleTheme.Pad, inRect.y + HeaderH + TabsH + 8f,
                inRect.width - ConsoleTheme.Pad * 2, inRect.height - HeaderH - TabsH - 8f - ConsoleTheme.Pad);

            if (tab != ConsoleTab.Alerts && !snap.IsConnected)
            {
                ConsoleTheme.PanelBox(body);
                ConsoleTheme.Centered(body, "EA_State_NoNetwork".Translate(), "EA_State_NoNetwork_Desc".Translate());
                return;
            }
            if (snap.Status == ConsoleStatus.Unpowered && tab != ConsoleTab.Alerts)
            {
                var banner = new Rect(body.x, body.y, body.width, 30f);
                ConsoleTheme.Fill(banner, new Color(ConsoleTheme.Warn.r, ConsoleTheme.Warn.g, ConsoleTheme.Warn.b, 0.14f));
                ConsoleTheme.Outline(banner, ConsoleTheme.Warn);
                ConsoleTheme.Label(banner.ContractedBy(10f, 0f), "EA_State_Unpowered".Translate(), ConsoleTheme.Warn);
                body.yMin += 38f;
            }

            switch (tab)
            {
                case ConsoleTab.Overview: overview.Draw(body, Console, snap, this); break;
                case ConsoleTab.Devices: devices.Draw(body, Console, snap); break;
                case ConsoleTab.Rooms: rooms.Draw(body, Console, snap); break;
                case ConsoleTab.Batteries: batteries.Draw(body, snap); break;
                case ConsoleTab.Alerts: alerts.Draw(body, monitor, snap); break;
            }
        }

        private void DrawHeader(Rect r, PowerNetworkSnapshot snap, CompPowerNetworkMonitor monitor)
        {
            ConsoleTheme.Fill(r, ConsoleTheme.Panel);
            ConsoleTheme.Fill(new Rect(r.x, r.yMax - 2f, r.width, 2f), ConsoleTheme.Accent);
            ConsoleTheme.Label(new Rect(r.x + 18f, r.y + 8f, 500f, 30f), Console.LabelCap, ConsoleTheme.TextColor, GameFont.Medium);
            ConsoleTheme.Label(new Rect(r.x + 18f, r.y + 36f, 600f, 20f), "EA_Header_Subtitle".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);

            // Status and alert chips on the right, left of the close button.
            float x = r.xMax - 48f;
            Color statusColor = snap.Status == ConsoleStatus.Online ? ConsoleTheme.Good : snap.Status == ConsoleStatus.Unpowered ? ConsoleTheme.Warn : ConsoleTheme.Critical;
            var status = new Rect(x - 130f, r.y + 18f, 130f, 26f);
            ConsoleTheme.Pill(status, ("EA_ConsoleStatus_" + snap.Status).Translate(), statusColor);
            x = status.x - 8f;

            int count = monitor.Alerts.ActiveCount;
            AlertSeverity? worst = monitor.Alerts.HighestActiveSeverity;
            var chip = new Rect(x - 130f, r.y + 18f, 130f, 26f);
            if (count > 0 && worst.HasValue)
            {
                ConsoleTheme.Pill(chip, "EA_Header_Alerts".Translate(count.Named("COUNT")), ConsoleTheme.SeverityColor(worst.Value));
                if (Widgets.ButtonInvisible(chip)) tab = ConsoleTab.Alerts;
            }
            else ConsoleTheme.Pill(chip, "EA_Header_NoAlerts".Translate(), ConsoleTheme.TextDim);

            if (snap.IsConnected)
            {
                var net = new Rect(chip.x - 170f, r.y + 18f, 162f, 26f);
                float balance = snap.Stats.NetWatts;
                ConsoleTheme.Pill(net, "EA_Header_Net".Translate(PowerFormatting.SignedWatts(balance).Named("NET")),
                    balance < -0.5f ? ConsoleTheme.Critical : ConsoleTheme.Good);
            }
        }

        private void DrawTabs(Rect r, CompPowerNetworkMonitor monitor)
        {
            float w = 140f;
            for (int i = 0; i < 5; i++)
            {
                var t = (ConsoleTab)i;
                var b = new Rect(r.x + i * (w + 6f), r.y + 6f, w, r.height - 6f);
                string label = ("EA_Tab_" + t).Translate();
                if (t == ConsoleTab.Alerts && monitor.Alerts.ActiveCount > 0) label += " (" + monitor.Alerts.ActiveCount + ")";
                if (ConsoleTheme.Button(b, label, true, tab == t)) tab = t;
            }
        }
    }
}
