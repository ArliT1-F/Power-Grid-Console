using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Right-hand alert pointing at status beacons that are red, i.e. the rooms to look at first.</summary>
    public class Alert_RoomPowerCritical : Alert
    {
        private readonly List<Thing> culprits = new List<Thing>();

        public Alert_RoomPowerCritical()
        {
            defaultLabel = "EA_RoomAlert_Label".Translate();
            defaultPriority = AlertPriority.High;
        }

        private void Collect()
        {
            culprits.Clear();
            if (!EnergeticsAppliedMod.Settings.AlertsEnabled) return;
            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                PowerConsoleMapComponent comp = maps[m].GetComponent<PowerConsoleMapComponent>();
                if (comp == null) continue;
                IReadOnlyList<Building_StatusBeacon> beacons = comp.Beacons;
                for (int i = 0; i < beacons.Count; i++)
                {
                    Building_StatusBeacon b = beacons[i];
                    if (b != null && b.Spawned && b.IsLit && b.Status == RoomPowerStatus.Critical) culprits.Add(b);
                }
            }
        }

        public override AlertReport GetReport()
        {
            Collect();
            return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
        }

        public override TaggedString GetExplanation()
        {
            Collect();
            var sb = new StringBuilder();
            sb.Append("EA_RoomAlert_Desc".Translate());
            foreach (Thing t in culprits)
            {
                var beacon = (Building_StatusBeacon)t;
                RoomPowerReport r = beacon.PairedBreaker?.Report;
                if (r == null) continue;
                sb.AppendLine().Append("  - ").Append("EA_RoomAlert_Line".Translate(
                    PowerFormatting.Watts(r.RoomWatts).Named("WATTS"), PowerFormatting.Percent(r.Share).Named("SHARE"), r.StarvedCount.Named("STARVED")));
            }
            return sb.ToString();
        }
    }
}
