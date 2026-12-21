using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Network figures and storage on the left; current alerts, recent alert history and generators on
    /// the right. Replaces the former separate Alerts tab.
    /// </summary>
    public sealed class Panel_Overview
    {
        private const float Gap = 12f;
        private readonly List<PowerAlert> active = new List<PowerAlert>();
        private Vector2 rightScroll;
        private Vector2 genScroll;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap)
        {
            PowerNetworkStatistics s = snap.Stats;
            float colW = (r.width - Gap) / 2f;
            var left = new Rect(r.x, r.y, colW, r.height);
            var right = new Rect(left.xMax + Gap, r.y, colW, r.height);

            float y = left.y;
            y += ConsoleTheme.Heading(new Rect(left.x, y, left.width, 28f), "EA_Overview_NetworkHeading".Translate());
            float rh = ConsoleTheme.RowHeight;
            ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Generation".Translate(), PowerFormatting.Watts(s.GenerationWatts), ConsoleTheme.Good,
                "EA_Overview_Generators".Translate(s.GeneratorCount.Named("COUNT"))); y += rh;
            ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Consumption".Translate(), PowerFormatting.Watts(s.ConsumptionWatts), ConsoleTheme.TextColor); y += rh;
            ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Balance".Translate(), PowerFormatting.SignedWatts(s.NetWatts),
                s.NetWatts < -0.5f ? ConsoleTheme.Critical : ConsoleTheme.Good,
                s.NetWatts < -0.5f ? "EA_Overview_Draining".Translate() : "EA_Overview_Surplus".Translate()); y += rh;
            ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Devices".Translate(), s.DeviceCount.ToString(), ConsoleTheme.TextColor); y += rh;
            if (s.UnmonitoredCount > 0)
            {
                ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Unmonitored".Translate(), s.UnmonitoredCount.ToString(), ConsoleTheme.Warn,
                    "EA_Devices_UnmonitoredTip".Translate()); y += rh;
            }
            ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Overview_Controllable".Translate(), s.ControllableCount + " / " + s.DeviceCount, ConsoleTheme.TextColor,
                "EA_Overview_ControllableTip".Translate()); y += rh;

            y += 8f;
            y += ConsoleTheme.Heading(new Rect(left.x, y, left.width, 28f), "EA_Overview_Storage".Translate());
            float? frac = s.StorageFraction;
            if (!frac.HasValue)
            {
                ConsoleTheme.Label(new Rect(left.x + 4f, y, left.width, rh), "EA_Overview_NoBatteries".Translate(), ConsoleTheme.TextDim);
                y += rh;
            }
            else
            {
                EnergeticsSettings set = EnergeticsAppliedMod.Settings;
                float low = set.LowBatteryPercent / 100f, crit = set.CriticalBatteryPercent / 100f;
                ConsoleTheme.Bar(new Rect(left.x + 4f, y + 2f, left.width - 8f, 20f), frac.Value, ConsoleTheme.ChargeBar(frac.Value, low, crit));
                ConsoleTheme.Label(new Rect(left.x + 4f, y + 2f, left.width - 8f, 20f), PowerFormatting.Percent(frac.Value), ConsoleTheme.TextColor, GameFont.Small, TextAnchor.MiddleCenter);
                y += 26f;
                ConsoleTheme.StatRow(new Rect(left.x, y, left.width, rh), "EA_Batteries_Stored".Translate(),
                    PowerFormatting.WattDays(s.StoredWattDays) + " / " + PowerFormatting.WattDays(s.CapacityWattDays), ConsoleTheme.TextColor); y += rh;
            }

            y += 8f;
            y += ConsoleTheme.Heading(new Rect(left.x, y, left.width, 28f), "EA_Overview_GeneratorList".Translate());
            DrawGenerators(new Rect(left.x, y, left.width, left.yMax - y), snap);

            DrawAlerts(right, console.Monitor);
        }

        /// <summary>Overview when the console is not wired in: the reason plus the alert history.</summary>
        public void DrawDisconnected(Rect r, CompPowerNetworkMonitor monitor)
        {
            float colW = (r.width - Gap) / 2f;
            var left = new Rect(r.x, r.y, colW, r.height);
            ConsoleTheme.Empty(left, "EA_State_NoNetwork".Translate(), "EA_State_NoNetwork_Desc".Translate());
            DrawAlerts(new Rect(left.xMax + Gap, r.y, colW, r.height), monitor);
        }

        private void DrawGenerators(Rect r, PowerNetworkSnapshot snap)
        {
            var gens = snap.Generators;
            if (gens.Count == 0)
            {
                ConsoleTheme.Label(new Rect(r.x + 4f, r.y, r.width, ConsoleTheme.RowHeight), "EA_Overview_NoGenerators".Translate(), ConsoleTheme.Warn);
                return;
            }
            float rh = ConsoleTheme.RowHeight;
            var view = new Rect(0f, 0f, r.width - 16f, gens.Count * rh);
            Widgets.BeginScrollView(r, ref genScroll, view);
            for (int i = 0; i < gens.Count; i++)
            {
                PowerGeneratorRecord g = gens[i];
                var row = new Rect(0f, i * rh, view.width, rh);
                ConsoleTheme.Row(row, i);
                Color c = g.Status == GeneratorStatus.Producing ? ConsoleTheme.TextColor : g.Status == GeneratorStatus.Idle ? ConsoleTheme.TextDim : ConsoleTheme.Warn;
                ConsoleTheme.Label(new Rect(row.x + 4f, row.y, row.width * 0.5f, rh), g.Label, ConsoleTheme.TextColor);
                ConsoleTheme.Label(new Rect(row.x + row.width * 0.5f, row.y, row.width * 0.22f, rh), PowerFormatting.Watts(g.CurrentWatts), c, GameFont.Small, TextAnchor.MiddleRight);
                ConsoleTheme.Label(new Rect(row.x + row.width * 0.74f, row.y, row.width * 0.26f - 4f, rh), ("EA_Generator_" + g.Status).Translate(), c, GameFont.Tiny, TextAnchor.MiddleRight);
                if (Widgets.ButtonInvisible(row) && g.Building != null && g.Building.Spawned) CameraJumper.TryJumpAndSelect(g.Building);
            }
            Widgets.EndScrollView();
        }

        /// <summary>Current alerts (most severe first), then recent resolved ones.</summary>
        private void DrawAlerts(Rect r, CompPowerNetworkMonitor monitor)
        {
            float y = r.y;
            y += ConsoleTheme.Heading(new Rect(r.x, y, r.width, 28f), "EA_Overview_AlertsHeading".Translate());
            if (!EnergeticsAppliedMod.Settings.AlertsEnabled)
            {
                ConsoleTheme.Label(new Rect(r.x + 4f, y, r.width - 8f, 48f), "EA_State_AlertsDisabled_Desc".Translate(), ConsoleTheme.TextDim, GameFont.Small, TextAnchor.UpperLeft);
                return;
            }
            IReadOnlyList<PowerAlert> history = monitor.Alerts.History;
            active.Clear();
            monitor.Alerts.CollectActive(active);
            active.Sort((a, b) => b.Severity.CompareTo(a.Severity));
            int resolvedCount = history.Count - active.Count;

            const float alertH = 50f, histH = 24f;
            float contentH = (active.Count == 0 ? 28f : active.Count * (alertH + 4f)) + (resolvedCount > 0 ? 30f + resolvedCount * histH : 0f);
            var outer = new Rect(r.x, y, r.width, r.yMax - y);
            var view = new Rect(0f, 0f, outer.width - 16f, Mathf.Max(contentH, outer.height - 4f));
            Widgets.BeginScrollView(outer, ref rightScroll, view);
            float vy = 0f;
            int now = Find.TickManager.TicksGame;
            if (active.Count == 0)
            {
                ConsoleTheme.Label(new Rect(4f, vy, view.width - 8f, 26f), "EA_Overview_AllClear".Translate(), ConsoleTheme.Good);
                vy += 28f;
            }
            foreach (PowerAlert a in active)
            {
                var card = new Rect(0f, vy, view.width, alertH);
                Widgets.DrawLightHighlight(card);
                Color c = ConsoleTheme.SeverityColor(a.Severity);
                Widgets.DrawBoxSolid(new Rect(card.x, card.y, 3f, card.height), c);
                ConsoleTheme.Label(new Rect(card.x + 10f, card.y + 2f, card.width - 14f, 22f), PowerAlert.TitleKey(a.Type).Translate(), c);
                ConsoleTheme.Label(new Rect(card.x + 10f, card.y + 24f, card.width - 14f, 22f),
                    PowerAlertNotifier.DetailText(a) + "  ·  " + "EA_Alerts_ActiveFor".Translate((now - a.StartTick).ToStringTicksToPeriod().Named("TIME")),
                    ConsoleTheme.TextDim, GameFont.Tiny);
                TooltipHandler.TipRegion(card, PowerAlert.DescriptionKey(a.Type).Translate());
                vy += alertH + 4f;
            }
            if (resolvedCount > 0)
            {
                vy += 6f;
                ConsoleTheme.Label(new Rect(4f, vy, view.width, 22f), "EA_Alerts_History".Translate(), ConsoleTheme.TextDim);
                vy += 24f;
                int index = 0;
                foreach (PowerAlert a in history)
                {
                    if (a.Active) continue;
                    var row = new Rect(0f, vy, view.width, histH);
                    ConsoleTheme.Row(row, index++);
                    ConsoleTheme.Label(new Rect(row.x + 6f, row.y, row.width * 0.5f, histH), PowerAlert.TitleKey(a.Type).Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
                    string when = a.EndedQuietly
                        ? "EA_Alerts_Cleared".Translate((now - a.EndTick).ToStringTicksToPeriod().Named("TIME"))
                        : "EA_Alerts_Resolved".Translate((now - a.EndTick).ToStringTicksToPeriod().Named("TIME"));
                    ConsoleTheme.Label(new Rect(row.x + row.width * 0.5f, row.y, row.width * 0.5f - 6f, histH), when, ConsoleTheme.TextFaint, GameFont.Tiny, TextAnchor.MiddleRight);
                    vy += histH;
                }
            }
            Widgets.EndScrollView();
        }
    }
}
