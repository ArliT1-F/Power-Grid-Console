using System.Collections.Generic;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Drives monitoring for every console on a map. Each console is scanned once per monitoring
    /// interval, staggered by thing id so several consoles do not all scan on the same tick.
    /// Despawned or destroyed consoles are dropped here, so no reference outlives its building.
    /// </summary>
    public sealed class PowerConsoleMapComponent : MapComponent
    {
        private readonly List<CompPowerNetworkMonitor> monitors = new List<CompPowerNetworkMonitor>();

        public PowerConsoleMapComponent(Map map) : base(map) { }

        public IReadOnlyList<CompPowerNetworkMonitor> Monitors => monitors;

        public void Register(CompPowerNetworkMonitor monitor)
        {
            if (monitor != null && !monitors.Contains(monitor)) monitors.Add(monitor);
        }

        public override void MapComponentTick()
        {
            if (monitors.Count == 0) return;
            int tick = Find.TickManager.TicksGame;
            int interval = EnergeticsAppliedMod.Settings.MonitoringIntervalTicks;
            if (interval < EnergeticsSettings.MinMonitoringInterval) interval = EnergeticsSettings.MinMonitoringInterval;

            for (int i = monitors.Count - 1; i >= 0; i--)
            {
                CompPowerNetworkMonitor m = monitors[i];
                ThingWithComps parent = m?.parent;
                if (parent == null || parent.Destroyed || !parent.Spawned || parent.Map != map)
                {
                    monitors.RemoveAt(i);
                    continue;
                }
                bool due = (tick + parent.thingIDNumber) % interval == 0;
                if (due || m.RefreshRequested) m.Refresh(tick, due);
            }
        }

        /// <summary>
        /// The console that speaks for a network: the lowest thing id among connected consoles
        /// that currently see the same PowerNet. Every console still tracks its own alerts.
        /// </summary>
        public bool IsPrimaryFor(CompPowerNetworkMonitor monitor)
        {
            int net = monitor.Snapshot.NetworkId;
            // A disconnected console speaks only for itself.
            if (net == 0) return true;
            int id = monitor.parent.thingIDNumber;
            for (int i = 0; i < monitors.Count; i++)
            {
                CompPowerNetworkMonitor other = monitors[i];
                if (other == monitor || other?.parent == null || !other.parent.Spawned) continue;
                if (other.Snapshot.NetworkId == net && other.parent.thingIDNumber < id) return false;
            }
            return true;
        }
    }
}
