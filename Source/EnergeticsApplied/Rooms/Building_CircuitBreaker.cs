using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace EnergeticsApplied
{
    /// <summary>
    /// A room-scoped switchboard. It conducts power like a conduit and controls only switchable
    /// devices that stand in the same enclosed room and on the same network. It can cut the whole
    /// room (remembering what it cut, so restoring brings back exactly those devices), cut the
    /// biggest consumer, or switch any one device from a list sorted by draw.
    /// </summary>
    [StaticConstructorOnStartup]
    public class Building_CircuitBreaker : Building, IPowerControlSource
    {
        private List<Building> cutByBreaker = new List<Building>();
        private RoomPowerReport report = RoomPowerReport.None;
        private bool lastTripped;

        /// <summary>Lever-down sprite, built once on the main thread at startup (assets may not load elsewhere).</summary>
        private static readonly Graphic TrippedGraphic = BuildTrippedGraphic();

        private static Graphic BuildTrippedGraphic()
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("EA_CircuitBreaker");
            if (def?.graphicData == null) return null;
            var data = new GraphicData();
            data.CopyFrom(def.graphicData);
            data.texPath = def.graphicData.texPath + "_Tripped";
            return data.Graphic;
        }

        public RoomPowerReport Report => report;
        public bool HasCut => cutByBreaker.Count > 0;

        // ---- IPowerControlSource ----
        public Building SourceBuilding => this;
        public PowerNet ControlNet => PowerComp?.PowerNet;
        public bool ControlsOnline => Spawned && ControlNet != null && EnclosedRoom != null;
        public ControlCheck CheckScope(Building target)
        {
            Room room = EnclosedRoom;
            return room != null && target.Spawned && target.Position.GetRoom(target.Map) == room ? ControlCheck.Ok : ControlCheck.NotInRoom;
        }

        /// <summary>The enclosed room the breaker stands in (walled; roof optional), or null outdoors.</summary>
        public Room EnclosedRoom
        {
            get
            {
                if (!Spawned) return null;
                Room room = Position.GetRoom(Map);
                return PowerConsoleMapComponent.IsEnclosed(room) ? room : null;
            }
        }

        /// <summary>A powered status beacon on this breaker's network is in the room, so draw readings exist.</summary>
        public bool Monitored => report.Monitored;

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            map.GetComponent<PowerConsoleMapComponent>()?.Register(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref cutByBreaker, "eaCutByBreaker", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (cutByBreaker == null) cutByBreaker = new List<Building>();
                cutByBreaker.RemoveAll(b => b == null);
            }
        }

        /// <summary>Lever drawn down while the breaker holds devices it has cut.</summary>
        public override Graphic Graphic
        {
            get
            {
                return HasCut && TrippedGraphic != null ? TrippedGraphic : base.Graphic;
            }
        }

        /// <summary>Called by the map component on the monitoring cadence (and after any action).</summary>
        public void UpdateReport(RoomPowerReport next)
        {
            report = next;
            cutByBreaker.RemoveAll(b => b == null || b.Destroyed);
            if (HasCut != lastTripped && Spawned)
            {
                lastTripped = HasCut;
                DirtyMapMesh(Map);
            }
        }

        private void RefreshNow()
        {
            Map?.GetComponent<PowerConsoleMapComponent>()?.RefreshBreaker(this);
        }

        // ---- Actions ----

        public void CutRoom()
        {
            var targets = new List<Building>();
            foreach (PowerDeviceRecord d in report.Devices)
                if (d.HasSwitch && d.Switch == DeviceSwitchState.On) targets.Add(d.Building);
            var switched = new List<Building>();
            BulkOperationResult r = PowerBulkController.Apply(this, targets, false, switched);
            foreach (Building b in switched) if (!cutByBreaker.Contains(b)) cutByBreaker.Add(b);
            Feedback(r);
        }

        public void RestoreRoom()
        {
            List<Building> targets;
            if (HasCut) targets = new List<Building>(cutByBreaker);
            else
            {
                targets = new List<Building>();
                foreach (PowerDeviceRecord d in report.Devices)
                    if (d.HasSwitch && d.Switch == DeviceSwitchState.Off) targets.Add(d.Building);
            }
            BulkOperationResult r = PowerBulkController.Apply(this, targets, true);
            cutByBreaker.Clear();
            Feedback(r);
        }

        public void SwitchDevice(Building target, bool on)
        {
            SwitchOutcome o = PowerDeviceController.SetSwitch(this, target, on);
            if (o.Result == SwitchResult.Switched)
            {
                if (!on) { if (!cutByBreaker.Contains(target)) cutByBreaker.Add(target); }
                else cutByBreaker.Remove(target);
            }
            if (o.Succeeded) SoundDefOf.FlickSwitch.PlayOneShot(new TargetInfo(Position, Map));
            else Messages.Message(BulkSummary.DescribeFailure(target.LabelCap, o), new LookTargets(this), MessageTypeDefOf.RejectInput, false);
            RefreshNow();
        }

        private void Feedback(BulkOperationResult r)
        {
            if (r.Switched > 0) SoundDefOf.FlickSwitch.PlayOneShot(new TargetInfo(Position, Map));
            Messages.Message(BulkSummary.Describe(r), new LookTargets(this),
                r.Skipped + r.Failed > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, false);
            RefreshNow();
        }

        /// <summary>The highest-draw device in the room that can be switched off now.</summary>
        public PowerDeviceRecord BiggestConsumer()
        {
            PowerDeviceRecord best = null;
            foreach (PowerDeviceRecord d in report.Devices)
                if (d.HasSwitch && d.Switch == DeviceSwitchState.On && (best == null || d.CurrentWatts > best.CurrentWatts)) best = d;
            return best != null && best.CurrentWatts > 0.5f ? best : null;
        }

        // ---- UI ----

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Faction != Faction.OfPlayer) yield break;
            foreach (Gizmo g in RoomGizmos()) yield return g;
        }

        /// <summary>The breaker's commands; status beacons in the same room show these too.</summary>
        public IEnumerable<Gizmo> RoomGizmos()
        {
            RefreshIfStale();
            string offline = OfflineReason();
            int on = 0, off = 0;
            foreach (PowerDeviceRecord d in report.Devices)
            {
                if (!d.HasSwitch) continue;
                if (d.Switch == DeviceSwitchState.On) on++; else if (d.Switch == DeviceSwitchState.Off) off++;
            }

            var cut = new Command_Action
            {
                defaultLabel = "EA_Breaker_CutRoom".Translate(),
                defaultDesc = "EA_Breaker_CutRoom_Desc".Translate(on.Named("COUNT"),
                    (Monitored ? PowerFormatting.Watts(report.RoomWatts) : "EA_NoReading".Translate().ToString()).Named("WATTS")),
                icon = EnergeticsTextures.BreakerCutIcon,
                action = CutRoom
            };
            if (offline != null) cut.Disable(offline);
            else if (on == 0) cut.Disable("EA_Breaker_NothingOn".Translate());
            yield return cut;

            var restore = new Command_Action
            {
                defaultLabel = HasCut ? "EA_Breaker_Restore".Translate() : "EA_Breaker_AllOn".Translate(),
                defaultDesc = HasCut ? "EA_Breaker_Restore_Desc".Translate(cutByBreaker.Count.Named("COUNT")) : "EA_Breaker_AllOn_Desc".Translate(),
                icon = EnergeticsTextures.BreakerRestoreIcon,
                action = RestoreRoom
            };
            if (offline != null) restore.Disable(offline);
            else if (!HasCut && off == 0) restore.Disable("EA_Breaker_NothingOff".Translate());
            yield return restore;

            PowerDeviceRecord biggest = Monitored ? BiggestConsumer() : null;
            var shed = new Command_Action
            {
                defaultLabel = "EA_Breaker_CutBiggest".Translate(),
                defaultDesc = !Monitored ? "EA_Breaker_NeedsBeacon".Translate() : biggest != null
                    ? "EA_Breaker_CutBiggest_Desc".Translate(biggest.Label.Named("DEVICE"), PowerFormatting.Watts(biggest.CurrentWatts).Named("WATTS"))
                    : "EA_Breaker_CutBiggest_None".Translate(),
                icon = EnergeticsTextures.BreakerBiggestIcon,
                action = () => { if (biggest != null) SwitchDevice(biggest.Building, false); }
            };
            if (offline != null) shed.Disable(offline);
            else if (!Monitored) shed.Disable("EA_Breaker_NeedsBeacon".Translate());
            else if (biggest == null) shed.Disable("EA_Breaker_CutBiggest_None".Translate());
            yield return shed;

            var list = new Command_Action
            {
                defaultLabel = "EA_Breaker_Devices".Translate(),
                defaultDesc = "EA_Breaker_Devices_Desc".Translate(),
                icon = EnergeticsTextures.BreakerListIcon,
                action = ShowDeviceMenu
            };
            if (offline != null) list.Disable(offline);
            else if (report.Devices.Count == 0) list.Disable("EA_Breaker_NoDevices".Translate());
            yield return list;
        }

        private void ShowDeviceMenu()
        {
            var devices = new List<PowerDeviceRecord>(report.Devices);
            // Without a beacon the breaker cannot measure draw: list by name only.
            if (Monitored) devices.Sort((a, b) => b.CurrentWatts.CompareTo(a.CurrentWatts));
            else devices.Sort((a, b) => string.Compare(a.Label, b.Label, System.StringComparison.OrdinalIgnoreCase));
            var options = new List<FloatMenuOption>();
            foreach (PowerDeviceRecord d in devices)
            {
                PowerDeviceRecord rec = d;
                string state = d.Switch == DeviceSwitchState.On ? "EA_Switch_On".Translate() : d.Switch == DeviceSwitchState.Off ? "EA_Switch_Off".Translate() : "EA_Switch_None".Translate();
                string label = d.Label + "  ·  " + (Monitored ? PowerFormatting.Watts(d.CurrentWatts) : "EA_NoReading".Translate().ToString()) + "  ·  " + state;
                if (!d.HasSwitch) { options.Add(new FloatMenuOption(label + "  (" + "EA_Devices_ReadOnly".Translate() + ")", null)); continue; }
                bool turnOn = d.Switch != DeviceSwitchState.On;
                string verb = turnOn ? "EA_Devices_TurnOn".Translate() : "EA_Devices_TurnOff".Translate();
                options.Add(new FloatMenuOption(label + "  →  " + verb, () => SwitchDevice(rec.Building, turnOn)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        public void RefreshIfStale()
        {
            if (Find.TickManager != null && (report.Tick < 0 || Find.TickManager.TicksGame - report.Tick > 30)) RefreshNow();
        }

        public string OfflineReason()
        {
            if (!Spawned) return "EA_Breaker_Offline".Translate();
            if (EnclosedRoom == null) return "EA_Breaker_NotEnclosed".Translate();
            if (ControlNet == null) return "EA_Breaker_NotConnected".Translate();
            return null;
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseText = base.GetInspectString();
            if (!baseText.NullOrEmpty()) sb.Append(baseText);
            string offline = OfflineReason();
            if (sb.Length > 0) sb.AppendLine();
            if (offline != null) { sb.Append(offline); return sb.ToString(); }
            if (report.Tick < 0) return sb.ToString().TrimEnd();
            if (Monitored)
            {
                sb.Append("EA_Breaker_Inspect".Translate(report.Devices.Count.Named("COUNT"), PowerFormatting.Watts(report.RoomWatts).Named("WATTS"),
                    PowerFormatting.Percent(report.Share).Named("SHARE")));
                sb.AppendLine().Append("EA_Breaker_Status".Translate(("EA_RoomStatus_" + report.Status).Translate().Named("STATUS")));
            }
            else
            {
                sb.Append("EA_Breaker_InspectUnmonitored".Translate(report.Devices.Count.Named("COUNT")));
            }
            if (HasCut) sb.AppendLine().Append("EA_Breaker_HoldingCut".Translate(cutByBreaker.Count.Named("COUNT")));
            return sb.ToString();
        }
    }
}
