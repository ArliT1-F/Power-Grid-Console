using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// A small lamp that pairs with the circuit breaker in its room and shows that room's power
    /// status: green (fine), amber (the grid is struggling and this room is a big consumer), red
    /// (critical and this room is a big consumer or its devices are starved). Selecting it offers the
    /// breaker's commands, so the player can act from where they noticed the problem.
    /// </summary>
    public class Building_StatusBeacon : Building
    {
        private static readonly Dictionary<RoomPowerStatus, Graphic> Graphics = new Dictionary<RoomPowerStatus, Graphic>();
        private static Graphic offGraphic;

        private RoomPowerStatus shown = RoomPowerStatus.Unknown;
        private bool shownPowered;
        private CompPowerTrader power;
        private CompGlower glower;

        public RoomPowerStatus Status { get; private set; } = RoomPowerStatus.Unknown;
        public Building_CircuitBreaker PairedBreaker { get; private set; }

        private CompPowerTrader Power => power ?? (power = GetComp<CompPowerTrader>());
        private CompGlower Glower => glower ?? (glower = GetComp<CompGlower>());
        public bool IsLit => Power == null || Power.PowerOn;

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

        /// <summary>Called by the map component after breakers are evaluated.</summary>
        public void UpdateStatus(Building_CircuitBreaker breaker)
        {
            PairedBreaker = breaker;
            Status = breaker == null ? RoomPowerStatus.Unknown : breaker.Report.Status;
            bool lit = IsLit;
            if (Status == shown && lit == shownPowered) return;
            shown = Status;
            shownPowered = lit;
            if (Glower != null && Spawned) Glower.GlowColor = GlowFor(Status);
            if (Spawned) DirtyMapMesh(Map);
        }

        public override Graphic Graphic
        {
            get
            {
                if (!Spawned) return base.Graphic;
                string path = def.graphicData.texPath;
                Vector2 size = def.graphicData.drawSize;
                if (!IsLit) return offGraphic ?? (offGraphic = GraphicDatabase.Get<Graphic_Single>(path + "_Off", ShaderDatabase.Cutout, size, Color.white));
                Graphic g;
                if (!Graphics.TryGetValue(Status, out g))
                {
                    g = GraphicDatabase.Get<Graphic_Single>(path + "_" + Status, ShaderDatabase.Cutout, size, Color.white);
                    Graphics[Status] = g;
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
            if (PairedBreaker == null) sb.Append("EA_Beacon_NoBreaker".Translate());
            else
            {
                RoomPowerReport r = PairedBreaker.Report;
                sb.Append("EA_Breaker_Status".Translate(("EA_RoomStatus_" + Status).Translate().Named("STATUS")));
                if (r.Tick >= 0 && r.Enclosed && r.Connected)
                    sb.AppendLine().Append("EA_Breaker_Inspect".Translate(r.Devices.Count.Named("COUNT"), PowerFormatting.Watts(r.RoomWatts).Named("WATTS"),
                        PowerFormatting.Percent(r.Share).Named("SHARE")));
            }
            return sb.ToString();
        }
    }
}
