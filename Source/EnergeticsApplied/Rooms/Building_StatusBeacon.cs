using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// A wall-mounted, always-on room monitor (1 W, no switch). While powered it measures the room it
    /// faces and reports to any power management console on the same network: without one, the
    /// console cannot see per-device draw in that room. Its lamp shows the room's status: green
    /// (fine), amber (the grid is struggling and this room is a major consumer), red (critical and
    /// this room is a major consumer or losing power). Selecting it offers the controls of the
    /// circuit breaker in the same room, if there is one.
    /// </summary>
    public class Building_StatusBeacon : Building
    {
        private static readonly Dictionary<string, Graphic> Graphics = new Dictionary<string, Graphic>();

        private RoomPowerStatus shown = RoomPowerStatus.Unknown;
        private bool shownLit;
        private CompPowerTrader power;
        private CompGlower glower;

        public RoomPowerStatus Status { get; private set; } = RoomPowerStatus.Unknown;
        public RoomPowerReport Report { get; private set; }
        public Building_CircuitBreaker PairedBreaker { get; private set; }

        private CompPowerTrader Power => power ?? (power = GetComp<CompPowerTrader>());
        private CompGlower Glower => glower ?? (glower = GetComp<CompGlower>());
        public PowerNet PowerNet => Power?.PowerNet;
        /// <summary>Connected and receiving power: the only state in which it can monitor.</summary>
        public bool IsLit => Spawned && Power != null && Power.PowerNet != null && Power.PowerOn;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            map.GetComponent<PowerConsoleMapComponent>()?.Register(this);
        }

        public static ColorInt GlowFor(RoomPowerStatus s)
        {
            switch (s)
            {
                case RoomPowerStatus.Normal: return new ColorInt(110, 200, 120, 0);
                case RoomPowerStatus.Warning: return new ColorInt(235, 170, 60, 0);
                case RoomPowerStatus.Critical: return new ColorInt(235, 75, 60, 0);
                default: return new ColorInt(200, 200, 190, 0);
            }
        }

        /// <summary>Called by the map component after rooms are evaluated.</summary>
        public void UpdateStatus(RoomPowerReport report, Building_CircuitBreaker breaker)
        {
            Report = report;
            PairedBreaker = breaker;
            bool lit = IsLit;
            Status = lit && report != null && report.Monitored ? report.Status : RoomPowerStatus.Unknown;
            if (Status == shown && lit == shownLit) return;
            shown = Status;
            shownLit = lit;
            if (Glower != null && Spawned) Glower.GlowColor = GlowFor(Status);
            if (Spawned) DirtyMapMesh(Map);
        }

        /// <summary>Texture follows status; built from a copy of the def's graphic data so the wall offsets apply.</summary>
        public override Graphic Graphic
        {
            get
            {
                if (!Spawned) return base.Graphic;
                string suffix = IsLit ? "_" + Status : "_Off";
                Graphic g;
                if (!Graphics.TryGetValue(suffix, out g))
                {
                    var data = new GraphicData();
                    data.CopyFrom(def.graphicData);
                    data.texPath = def.graphicData.texPath + suffix;
                    g = data.Graphic;
                    Graphics[suffix] = g;
                }
                return g;
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Faction != Faction.OfPlayer || PairedBreaker == null || !PairedBreaker.Spawned) yield break;
            foreach (Gizmo g in PairedBreaker.RoomGizmos()) yield return g;
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseText = base.GetInspectString();
            if (!baseText.NullOrEmpty()) sb.Append(baseText);
            if (sb.Length > 0) sb.AppendLine();
            Room room = Map?.GetComponent<PowerConsoleMapComponent>()?.EnclosedRoomOf(this);
            if (room == null) { sb.Append("EA_Beacon_NotInRoom".Translate()); return sb.ToString(); }
            if (!IsLit) { sb.Append("EA_Beacon_NoPower".Translate()); return sb.ToString(); }
            sb.Append("EA_Breaker_Status".Translate(("EA_RoomStatus_" + Status).Translate().Named("STATUS")));
            if (Report != null && Report.Monitored)
                sb.AppendLine().Append("EA_Breaker_Inspect".Translate(Report.Devices.Count.Named("COUNT"), PowerFormatting.Watts(Report.RoomWatts).Named("WATTS"),
                    PowerFormatting.Percent(Report.Share).Named("SHARE")));
            sb.AppendLine().Append(PairedBreaker != null ? "EA_Beacon_Paired".Translate() : "EA_Beacon_NoBreaker".Translate());
            return sb.ToString();
        }
    }
}
