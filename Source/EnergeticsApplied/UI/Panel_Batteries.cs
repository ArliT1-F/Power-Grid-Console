using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Read-only storage view: aggregate (ratio of sums) and every battery on the network.</summary>
    public sealed class Panel_Batteries
    {
        private Vector2 scroll;

        public void Draw(Rect r, PowerNetworkSnapshot snap)
        {
            PowerNetworkStatistics s = snap.Stats;
            if (s.BatteryCount + s.CapacitorCount == 0)
            {
                ConsoleTheme.Empty(r, "EA_State_NoBatteries".Translate(), "EA_State_NoBatteries_Desc".Translate());
                return;
            }
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            float low = settings.LowBatteryPercent / 100f, crit = settings.CriticalBatteryPercent / 100f;
            float frac = s.StorageFraction ?? 0f;
            int charging = 0, discharging = 0;
            foreach (PowerBatteryRecord b in snap.Batteries)
            {
                if (b.Trend == BatteryTrend.Charging) charging++;
                else if (b.Trend == BatteryTrend.Discharging) discharging++;
            }

            float y = r.y;
            float colW = (r.width - 12f) / 2f;
            ConsoleTheme.StatRow(new Rect(r.x, y, colW, 26f), "EA_Batteries_Stored".Translate(),
                PowerFormatting.WattDays(s.StoredWattDays) + " / " + PowerFormatting.WattDays(s.CapacityWattDays), ConsoleTheme.TextColor);
            ConsoleTheme.StatRow(new Rect(r.x + colW + 12f, y, colW, 26f), "EA_Batteries_Trend".Translate(),
                "EA_Batteries_TrendSub".Translate(charging.Named("CHARGING"), discharging.Named("DISCHARGING")),
                discharging > 0 ? ConsoleTheme.Warn : ConsoleTheme.TextColor);
            y += 30f;
            var big = new Rect(r.x, y, r.width, 24f);
            ConsoleTheme.Bar(big, frac, ConsoleTheme.ChargeBar(frac, low, crit));
            ConsoleTheme.Label(big, "EA_Batteries_AggregateLine".Translate(PowerFormatting.Percent(frac).Named("PERCENT")), ConsoleTheme.TextColor, GameFont.Small, TextAnchor.MiddleCenter);
            TooltipHandler.TipRegion(big, "EA_Batteries_AggregateSub".Translate());
            Mark(big, low, ConsoleTheme.Warn);
            Mark(big, crit, ConsoleTheme.Critical);
            y += 32f;
            if (s.CapacitorCount > 0)
            {
                ConsoleTheme.StatRow(new Rect(r.x, y, r.width, 26f), "EA_Batteries_Capacitors".Translate(s.CapacitorCount.Named("COUNT")),
                    PowerFormatting.WattDays(s.CapacitorStoredWattDays) + " / " + PowerFormatting.WattDays(s.CapacitorCapacityWattDays), ConsoleTheme.TextDim,
                    "EA_Batteries_CapacitorsTip".Translate());
                y += 28f;
            }

            const float rh = 30f;
            var list = new Rect(r.x, y, r.width, r.yMax - y);
            var view = new Rect(0f, 0f, list.width - 16f, snap.Batteries.Count * rh);
            Widgets.BeginScrollView(list, ref scroll, view);
            for (int i = 0; i < snap.Batteries.Count; i++)
            {
                PowerBatteryRecord b = snap.Batteries[i];
                var row = new Rect(0f, i * rh, view.width, rh);
                ConsoleTheme.Row(row, i);
                float bf = b.Fraction ?? 0f;
                ConsoleTheme.Label(new Rect(row.x + 4f, row.y, 170f, rh), b.IsCapacitor ? b.Label + " " + "EA_Batteries_CapacitorTag".Translate() : b.Label,
                    b.IsCapacitor ? ConsoleTheme.TextDim : ConsoleTheme.TextColor);
                var bar = new Rect(row.x + 180f, row.y + 6f, row.width - 180f - 290f, rh - 12f);
                ConsoleTheme.Bar(bar, bf, ConsoleTheme.ChargeBar(bf, low, crit));
                ConsoleTheme.Label(new Rect(bar.xMax + 8f, row.y, 160f, rh),
                    PowerFormatting.WattDays(b.StoredWattDays) + " / " + PowerFormatting.WattDays(b.CapacityWattDays), ConsoleTheme.TextDim, GameFont.Tiny);
                string state = b.StunnedByEmp ? "EA_Trend_Stunned".Translate().ToString() : ("EA_Trend_" + b.Trend).Translate().ToString();
                if (b.TrendWatts.HasValue && b.Trend != BatteryTrend.Steady && !b.StunnedByEmp) state += " " + PowerFormatting.SignedWatts(b.TrendWatts.Value);
                Color sc = b.StunnedByEmp ? ConsoleTheme.Critical : b.Trend == BatteryTrend.Discharging ? ConsoleTheme.Warn : b.Trend == BatteryTrend.Charging ? ConsoleTheme.Good : ConsoleTheme.TextDim;
                ConsoleTheme.Label(new Rect(row.xMax - 124f, row.y, 120f, rh), state, sc, GameFont.Tiny, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(row, "EA_Batteries_TrendTip".Translate());
                if (Widgets.ButtonInvisible(row) && b.Building != null && b.Building.Spawned) CameraJumper.TryJumpAndSelect(b.Building);
            }
            Widgets.EndScrollView();
        }

        private static void Mark(Rect bar, float fraction, Color c)
        {
            float x = bar.x + bar.width * fraction;
            Widgets.DrawBoxSolid(new Rect(x - 1f, bar.y - 2f, 2f, bar.height + 4f), c);
        }
    }
}
