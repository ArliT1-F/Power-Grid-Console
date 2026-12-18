using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Network totals, storage summary, generators and the current alerts at a glance.</summary>
    public sealed class Panel_Overview
    {
        private readonly List<PowerAlert> active = new List<PowerAlert>();
        private Vector2 genScroll;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, Window_PowerManagement window)
        {
            PowerNetworkStatistics s = snap.Stats;
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            bool empty = s.DeviceCount == 0 && s.GeneratorCount == 0 && s.BatteryCount == 0;

            const float tileH = 78f, gap = 10f;
            float tileW = (r.width - gap * 3) / 4f;
            float y = r.y;

            Color netColor = s.NetWatts < -0.5f ? ConsoleTheme.Critical : ConsoleTheme.Good;
            ConsoleTheme.Tile(Cell(r, 0, y, tileW, tileH, gap), "EA_Overview_Generation".Translate(), PowerFormatting.Watts(s.GenerationWatts),
                "EA_Overview_Generators".Translate(s.GeneratorCount.Named("COUNT")), ConsoleTheme.Good);
            ConsoleTheme.Tile(Cell(r, 1, y, tileW, tileH, gap), "EA_Overview_Consumption".Translate(), PowerFormatting.Watts(s.ConsumptionWatts),
                "EA_Overview_ActiveDevices".Translate(s.ActiveDeviceCount.Named("COUNT")), ConsoleTheme.Accent);
            ConsoleTheme.Tile(Cell(r, 2, y, tileW, tileH, gap), "EA_Overview_Balance".Translate(), PowerFormatting.SignedWatts(s.NetWatts),
                s.NetWatts < -0.5f ? "EA_Overview_Draining".Translate() : "EA_Overview_Surplus".Translate(), netColor);

            float? frac = s.StorageFraction;
            Color storeColor = frac.HasValue
                ? ConsoleTheme.ChargeColor(frac.Value, settings.LowBatteryPercent / 100f, settings.CriticalBatteryPercent / 100f)
                : ConsoleTheme.TextDim;
            ConsoleTheme.Tile(Cell(r, 3, y, tileW, tileH, gap), "EA_Overview_Storage".Translate(),
                frac.HasValue ? PowerFormatting.Percent(frac.Value) : "EA_None".Translate().ToString(),
                frac.HasValue
                    ? "EA_Overview_StorageSub".Translate(PowerFormatting.WattDays(s.StoredWattDays).Named("STORED"), PowerFormatting.WattDays(s.CapacityWattDays).Named("CAP"))
                    : "EA_Overview_NoBatteries".Translate(),
                storeColor);

            y += tileH + gap;
            ConsoleTheme.Tile(Cell(r, 0, y, tileW, tileH, gap), "EA_Overview_Devices".Translate(), s.DeviceCount.ToString(),
                "EA_Overview_DevicesSub".Translate(s.UnpoweredWantingCount.Named("COUNT")), ConsoleTheme.Info);
            ConsoleTheme.Tile(Cell(r, 1, y, tileW, tileH, gap), "EA_Overview_Controllable".Translate(), s.ControllableCount.ToString(),
                "EA_Overview_ControllableSub".Translate(), ConsoleTheme.Info);
            ConsoleTheme.Tile(Cell(r, 2, y, tileW, tileH, gap), "EA_Overview_ReadOnly".Translate(), s.NonControllableCount.ToString(),
                "EA_Overview_ReadOnlySub".Translate(), ConsoleTheme.TextDim);
            Color statusColor = snap.Status == ConsoleStatus.Online ? ConsoleTheme.Good : ConsoleTheme.Warn;
            ConsoleTheme.Tile(Cell(r, 3, y, tileW, tileH, gap), "EA_Overview_Status".Translate(), ("EA_ConsoleStatus_" + snap.Status).Translate(),
                snap.TopologyChanged ? "EA_Overview_Rewired".Translate() : "EA_Overview_Updated".Translate((Find.TickManager.TicksGame - snap.Tick).Named("TICKS")),
                statusColor);

            y += tileH + gap + 4f;
            var lower = new Rect(r.x, y, r.width, r.yMax - y);
            if (empty)
            {
                ConsoleTheme.PanelBox(lower);
                ConsoleTheme.Centered(lower, "EA_State_Empty".Translate(), "EA_State_Empty_Desc".Translate());
                return;
            }

            var left = new Rect(lower.x, lower.y, lower.width * 0.5f - gap / 2f, lower.height);
            var right = new Rect(left.xMax + gap, lower.y, lower.width - left.width - gap, lower.height);
            DrawAlerts(left, console, window);
            DrawGenerators(right, snap);
        }

        private static Rect Cell(Rect r, int col, float y, float w, float h, float gap) => new Rect(r.x + col * (w + gap), y, w, h);

        private void DrawAlerts(Rect r, Building_PowerManagementConsole console, Window_PowerManagement window)
        {
            ConsoleTheme.PanelBox(r);
            ConsoleTheme.Caption(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 26f), "EA_Overview_ActiveAlerts".Translate());
            active.Clear();
            console.Monitor.Alerts.CollectActive(active);
            var inner = new Rect(r.x + 10f, r.y + 34f, r.width - 20f, r.height - 44f);
            if (active.Count == 0)
            {
                ConsoleTheme.Label(inner.TopPartPixels(28f), "EA_Overview_AllClear".Translate(), ConsoleTheme.Good);
                return;
            }
            active.Sort((a, b) => b.Severity.CompareTo(a.Severity));
            float y = inner.y;
            for (int i = 0; i < active.Count && y + 44f <= inner.yMax; i++)
            {
                PowerAlert a = active[i];
                var row = new Rect(inner.x, y, inner.width, 40f);
                ConsoleTheme.Fill(row, ConsoleTheme.PanelRaised);
                ConsoleTheme.Fill(new Rect(row.x, row.y, 3f, row.height), ConsoleTheme.SeverityColor(a.Severity));
                ConsoleTheme.Label(new Rect(row.x + 10f, row.y + 2f, row.width - 14f, 20f), PowerAlert.TitleKey(a.Type).Translate(),
                    ConsoleTheme.SeverityColor(a.Severity));
                ConsoleTheme.Label(new Rect(row.x + 10f, row.y + 20f, row.width - 14f, 18f), PowerAlertNotifier.DetailText(a), ConsoleTheme.TextDim, GameFont.Tiny);
                if (Widgets.ButtonInvisible(row)) window.SwitchTo(ConsoleTab.Alerts);
                y += 44f;
            }
        }

        private void DrawGenerators(Rect r, PowerNetworkSnapshot snap)
        {
            ConsoleTheme.PanelBox(r);
            ConsoleTheme.Caption(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 26f), "EA_Overview_GeneratorList".Translate());
            var inner = new Rect(r.x + 10f, r.y + 34f, r.width - 20f, r.height - 44f);
            var gens = snap.Generators;
            if (gens.Count == 0)
            {
                ConsoleTheme.Label(inner.TopPartPixels(28f), "EA_Overview_NoGenerators".Translate(), ConsoleTheme.Warn);
                return;
            }
            var view = new Rect(0f, 0f, inner.width - 16f, gens.Count * ConsoleTheme.RowHeight);
            Widgets.BeginScrollView(inner, ref genScroll, view);
            for (int i = 0; i < gens.Count; i++)
            {
                PowerGeneratorRecord g = gens[i];
                var row = new Rect(0f, i * ConsoleTheme.RowHeight, view.width, ConsoleTheme.RowHeight);
                if (i % 2 == 1) ConsoleTheme.Fill(row, ConsoleTheme.RowAlt);
                Color c = g.Status == GeneratorStatus.Producing ? ConsoleTheme.Good : g.Status == GeneratorStatus.Idle ? ConsoleTheme.TextDim : ConsoleTheme.Warn;
                ConsoleTheme.Label(new Rect(row.x + 6f, row.y, row.width * 0.5f, row.height), g.Label, ConsoleTheme.TextColor);
                ConsoleTheme.Label(new Rect(row.x + row.width * 0.5f, row.y, row.width * 0.25f, row.height), PowerFormatting.Watts(g.CurrentWatts), c, GameFont.Small, TextAnchor.MiddleRight);
                ConsoleTheme.Label(new Rect(row.x + row.width * 0.77f, row.y, row.width * 0.23f, row.height), ("EA_Generator_" + g.Status).Translate(), c, GameFont.Tiny, TextAnchor.MiddleRight);
            }
            Widgets.EndScrollView();
        }
    }
}
