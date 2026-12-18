using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Read-only storage view: aggregate (ratio of sums) plus every battery on the network.</summary>
    public sealed class Panel_Batteries
    {
        private Vector2 scroll;

        public void Draw(Rect r, PowerNetworkSnapshot snap)
        {
            PowerNetworkStatistics s = snap.Stats;
            if (s.BatteryCount == 0)
            {
                ConsoleTheme.PanelBox(r);
                ConsoleTheme.Centered(r, "EA_State_NoBatteries".Translate(), "EA_State_NoBatteries_Desc".Translate());
                return;
            }
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            float low = settings.LowBatteryPercent / 100f, crit = settings.CriticalBatteryPercent / 100f;
            float frac = s.StorageFraction ?? 0f;

            const float gap = 10f, tileH = 78f;
            float tileW = (r.width - gap * 3) / 4f;
            Color fc = ConsoleTheme.ChargeColor(frac, low, crit);
            int charging = 0, discharging = 0;
            for (int i = 0; i < snap.Batteries.Count; i++)
            {
                if (snap.Batteries[i].Trend == BatteryTrend.Charging) charging++;
                else if (snap.Batteries[i].Trend == BatteryTrend.Discharging) discharging++;
            }
            ConsoleTheme.Tile(new Rect(r.x, r.y, tileW, tileH), "EA_Batteries_Stored".Translate(), PowerFormatting.WattDays(s.StoredWattDays), null, fc);
            ConsoleTheme.Tile(new Rect(r.x + (tileW + gap), r.y, tileW, tileH), "EA_Batteries_Capacity".Translate(), PowerFormatting.WattDays(s.CapacityWattDays),
                "EA_Batteries_Count".Translate(s.BatteryCount.Named("COUNT")), ConsoleTheme.Info);
            ConsoleTheme.Tile(new Rect(r.x + (tileW + gap) * 2, r.y, tileW, tileH), "EA_Batteries_Aggregate".Translate(), PowerFormatting.Percent(frac),
                "EA_Batteries_AggregateSub".Translate(), fc);
            ConsoleTheme.Tile(new Rect(r.x + (tileW + gap) * 3, r.y, tileW, tileH), "EA_Batteries_Trend".Translate(),
                discharging > 0 ? "EA_Trend_Discharging".Translate() : charging > 0 ? "EA_Trend_Charging".Translate() : "EA_Trend_Steady".Translate(),
                "EA_Batteries_TrendSub".Translate(charging.Named("CHARGING"), discharging.Named("DISCHARGING")),
                discharging > 0 ? ConsoleTheme.Warn : ConsoleTheme.Good);

            float y = r.y + tileH + gap;
            var big = new Rect(r.x, y, r.width, 22f);
            ConsoleTheme.Bar(big, frac, fc);
            DrawThresholdMark(big, low, ConsoleTheme.Warn);
            DrawThresholdMark(big, crit, ConsoleTheme.Critical);
            y += 22f + gap;

            var list = new Rect(r.x, y, r.width, r.yMax - y);
            ConsoleTheme.PanelBox(list);
            var header = new Rect(list.x + 10f, list.y + 4f, list.width - 20f, 24f);
            ConsoleTheme.Label(new Rect(header.x, header.y, 260f, 24f), "EA_Col_Battery".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            ConsoleTheme.Label(new Rect(header.x + 270f, header.y, 300f, 24f), "EA_Col_Charge".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            ConsoleTheme.Label(new Rect(header.xMax - 330f, header.y, 160f, 24f), "EA_Col_Stored".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleRight);
            ConsoleTheme.Label(new Rect(header.xMax - 160f, header.y, 160f, 24f), "EA_Col_State".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleRight);

            var inner = new Rect(list.x + 10f, list.y + 30f, list.width - 20f, list.height - 36f);
            var view = new Rect(0f, 0f, inner.width - 16f, snap.Batteries.Count * 34f);
            Widgets.BeginScrollView(inner, ref scroll, view);
            for (int i = 0; i < snap.Batteries.Count; i++)
            {
                PowerBatteryRecord b = snap.Batteries[i];
                var row = new Rect(0f, i * 34f, view.width, 34f);
                if (i % 2 == 1) ConsoleTheme.Fill(row, ConsoleTheme.RowAlt);
                if (Mouse.IsOver(row)) ConsoleTheme.Fill(row, ConsoleTheme.RowHover);
                float bf = b.Fraction ?? 0f;
                Color bc = ConsoleTheme.ChargeColor(bf, low, crit);
                ConsoleTheme.Label(new Rect(row.x + 4f, row.y, 256f, row.height), b.Label, ConsoleTheme.TextColor);
                ConsoleTheme.Bar(new Rect(row.x + 270f, row.y + 10f, Mathf.Max(80f, row.width - 270f - 350f), 14f), bf, bc);
                ConsoleTheme.Label(new Rect(row.xMax - 330f, row.y, 160f, row.height),
                    PowerFormatting.WattDays(b.StoredWattDays) + " / " + PowerFormatting.WattDays(b.CapacityWattDays) + "  " + PowerFormatting.Percent(bf),
                    ConsoleTheme.TextColor, GameFont.Tiny, TextAnchor.MiddleRight);
                string state = b.StunnedByEmp ? "EA_Trend_Stunned".Translate().ToString() : ("EA_Trend_" + b.Trend).Translate().ToString();
                if (b.TrendWatts.HasValue && b.Trend != BatteryTrend.Steady && !b.StunnedByEmp)
                    state += " (" + PowerFormatting.SignedWatts(b.TrendWatts.Value) + ")";
                Color sc = b.StunnedByEmp ? ConsoleTheme.Critical : b.Trend == BatteryTrend.Discharging ? ConsoleTheme.Warn :
                    b.Trend == BatteryTrend.Charging ? ConsoleTheme.Good : ConsoleTheme.TextDim;
                ConsoleTheme.Label(new Rect(row.xMax - 160f, row.y, 160f, row.height), state, sc, GameFont.Tiny, TextAnchor.MiddleRight);
                TooltipHandler.TipRegion(row, "EA_Batteries_TrendTip".Translate());
                if (Widgets.ButtonInvisible(row) && b.Building != null && b.Building.Spawned) CameraJumper.TryJumpAndSelect(b.Building);
            }
            Widgets.EndScrollView();
        }

        private static void DrawThresholdMark(Rect bar, float fraction, Color c)
        {
            float x = bar.x + bar.width * fraction;
            ConsoleTheme.Fill(new Rect(x - 1f, bar.y - 3f, 2f, bar.height + 6f), c);
        }
    }
}
