using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// The console building. It owns no electrical logic of its own: vanilla CompPowerTrader handles
    /// its 100 W draw, and CompPowerNetworkMonitor reads the network it is wired into.
    /// </summary>
    public class Building_PowerManagementConsole : Building, IPowerControlSource
    {
        private CompPowerTrader powerTrader;
        private CompPowerNetworkMonitor monitor;

        public CompPowerTrader PowerTrader => powerTrader ?? (powerTrader = GetComp<CompPowerTrader>());
        public CompPowerNetworkMonitor Monitor => monitor ?? (monitor = GetComp<CompPowerNetworkMonitor>());

        // IPowerControlSource: the console controls its whole network while it is powered.
        public Building SourceBuilding => this;
        public PowerNet ControlNet => PowerTrader?.PowerNet;
        public bool ControlsOnline => Spawned && PowerTrader != null && PowerTrader.PowerNet != null && PowerTrader.PowerOn && !this.IsBrokenDown();
        public ControlCheck CheckScope(Building target)
        {
            PowerConsoleMapComponent rooms = Map?.GetComponent<PowerConsoleMapComponent>();
            Room room = rooms?.EnclosedRoomOf(target);
            if (room == null) return ControlCheck.Outdoors;
            return rooms.BreakerFor(room, ControlNet) != null ? ControlCheck.Ok : ControlCheck.NoBreaker;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
            if (Faction != Faction.OfPlayer) yield break;
            yield return new Command_Action
            {
                defaultLabel = "EA_OpenConsole".Translate(),
                defaultDesc = "EA_OpenConsole_Desc".Translate(),
                icon = EnergeticsTextures.OpenConsoleIcon,
                action = OpenConsole
            };
        }

        public void OpenConsole()
        {
            if (!Spawned) return;
            Monitor?.RefreshNow();
            Window_PowerManagement existing = Find.WindowStack.WindowOfType<Window_PowerManagement>();
            if (existing != null)
            {
                if (existing.Console == this) { existing.Close(); return; }
                existing.Close(false);
            }
            Find.WindowStack.Add(new Window_PowerManagement(this));
        }

        public override string GetInspectString()
        {
            var sb = new StringBuilder();
            string baseText = base.GetInspectString();
            if (!baseText.NullOrEmpty()) sb.Append(baseText);
            PowerNetworkSnapshot snap = Monitor?.Snapshot;
            if (snap != null && snap.Tick >= 0)
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append("EA_Inspect_Status".Translate(("EA_ConsoleStatus_" + snap.Status).Translate().Named("STATUS")));
                if (snap.IsConnected)
                {
                    sb.AppendLine();
                    sb.Append("EA_Inspect_Summary".Translate(
                        snap.Stats.DeviceCount.Named("DEVICES"),
                        PowerFormatting.SignedWatts(snap.Stats.NetWatts).Named("NET")));
                }
                int alerts = Monitor.Alerts.ActiveCount;
                if (alerts > 0)
                {
                    sb.AppendLine();
                    sb.Append("EA_Inspect_Alerts".Translate(alerts.Named("COUNT")));
                }
            }
            return sb.ToString();
        }
    }

    [StaticConstructorOnStartup]
    public static class EnergeticsTextures
    {
        public static readonly Texture2D OpenConsoleIcon = ContentFinder<Texture2D>.Get("UI/EnergeticsApplied/OpenConsole");
        public static readonly Texture2D BreakerCutIcon = ContentFinder<Texture2D>.Get("UI/EnergeticsApplied/BreakerCut");
        public static readonly Texture2D BreakerRestoreIcon = ContentFinder<Texture2D>.Get("UI/EnergeticsApplied/BreakerRestore");
        public static readonly Texture2D BreakerBiggestIcon = ContentFinder<Texture2D>.Get("UI/EnergeticsApplied/BreakerBiggest");
        public static readonly Texture2D BreakerListIcon = ContentFinder<Texture2D>.Get("UI/EnergeticsApplied/BreakerList");
    }
}
