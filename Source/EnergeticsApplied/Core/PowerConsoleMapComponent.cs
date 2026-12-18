using System.Collections.Generic;
using RimWorld;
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
        private readonly List<Building_CircuitBreaker> breakers = new List<Building_CircuitBreaker>();
        private readonly List<Building_StatusBeacon> beacons = new List<Building_StatusBeacon>();
        private readonly PowerNetworkScanner roomScanner = new PowerNetworkScanner();
        private readonly Dictionary<PowerNet, PowerNetworkSnapshot> netCache = new Dictionary<PowerNet, PowerNetworkSnapshot>();
        private int netCacheTick = -1;

        public PowerConsoleMapComponent(Map map) : base(map) { }

        public IReadOnlyList<CompPowerNetworkMonitor> Monitors => monitors;

        public IReadOnlyList<Building_StatusBeacon> Beacons => beacons;

        public void Register(CompPowerNetworkMonitor monitor)
        {
            if (monitor != null && !monitors.Contains(monitor)) monitors.Add(monitor);
        }

        public void Register(Building_CircuitBreaker breaker)
        {
            if (breaker != null && !breakers.Contains(breaker)) breakers.Add(breaker);
        }

        public void Register(Building_StatusBeacon beacon)
        {
            if (beacon != null && !beacons.Contains(beacon)) beacons.Add(beacon);
        }

        public override void MapComponentTick()
        {
            int tick = Find.TickManager.TicksGame;
            if (breakers.Count + beacons.Count > 0)
            {
                int roomInterval = EnergeticsAppliedMod.Settings.MonitoringIntervalTicks * 2;
                if (tick % roomInterval == 7 % roomInterval) RefreshRooms(tick);
            }
            if (monitors.Count == 0) return;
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

        // ---------------- rooms: breakers and beacons ----------------

        /// <summary>Re-evaluates one breaker now (after a player action) and the beacons that follow it.</summary>
        public void RefreshBreaker(Building_CircuitBreaker breaker)
        {
            RefreshRooms(Find.TickManager.TicksGame);
        }

        /// <summary>
        /// Evaluates every breaker's room, then marks the biggest-consuming room per network, then
        /// updates beacons. Each PowerNet is scanned at most once per tick, however many breakers share it.
        /// </summary>
        private void RefreshRooms(int tick)
        {
            breakers.RemoveAll(b => b == null || b.Destroyed || !b.Spawned || b.Map != map);
            beacons.RemoveAll(b => b == null || b.Destroyed || !b.Spawned || b.Map != map);
            if (netCacheTick != tick) { netCache.Clear(); netCacheTick = tick; }
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            float low = settings.LowBatteryPercent / 100f, crit = settings.CriticalBatteryPercent / 100f;

            var reports = new List<RoomPowerReport>(breakers.Count);
            for (int i = 0; i < breakers.Count; i++) reports.Add(BuildReport(breakers[i], tick));

            // The biggest-consuming room on each network is always considered significant.
            for (int i = 0; i < reports.Count; i++)
            {
                RoomPowerReport r = reports[i];
                if (!r.Connected || !r.Enclosed) continue;
                bool top = true;
                for (int j = 0; j < reports.Count && top; j++)
                {
                    RoomPowerReport o = reports[j];
                    if (j == i || !o.Connected || !o.Enclosed || o.NetworkId != r.NetworkId) continue;
                    if (o.RoomWatts > r.RoomWatts || (o.RoomWatts == r.RoomWatts && j < i)) top = false;
                }
                r.IsTopRoom = top;
                r.Status = RoomPowerEvaluator.Evaluate(r.Network, r.RoomWatts, r.StarvedCount, top, low, crit);
            }
            for (int i = 0; i < breakers.Count; i++) breakers[i].UpdateReport(reports[i]);

            for (int i = 0; i < beacons.Count; i++)
            {
                Building_StatusBeacon beacon = beacons[i];
                Room room = beacon.Position.GetRoom(map);
                Building_CircuitBreaker paired = null;
                if (room != null)
                    for (int j = 0; j < breakers.Count && paired == null; j++)
                        if (breakers[j].EnclosedRoom == room) paired = breakers[j];
                beacon.UpdateStatus(paired);
            }
        }

        private RoomPowerReport BuildReport(Building_CircuitBreaker breaker, int tick)
        {
            var report = new RoomPowerReport { Tick = tick };
            Room room = breaker.EnclosedRoom;
            PowerNet net = breaker.ControlNet;
            report.Enclosed = room != null;
            report.Connected = net != null;
            if (room == null || net == null) return report;

            PowerNetworkSnapshot snap;
            if (!netCache.TryGetValue(net, out snap))
            {
                snap = roomScanner.ScanNet(net, null, tick);
                netCache[net] = snap;
            }
            report.NetworkId = snap.NetworkId;
            report.Network = snap.Stats;
            for (int i = 0; i < snap.Devices.Count; i++)
            {
                PowerDeviceRecord d = snap.Devices[i];
                if (d.Building == null || !d.Building.Spawned || d.Building.Position.GetRoom(map) != room) continue;
                report.Devices.Add(d);
                report.RoomWatts += d.CurrentWatts;
                if (d.Electrical == DeviceElectricalState.Unpowered && d.Switch != DeviceSwitchState.Off) report.StarvedCount++;
            }
            report.Share = RoomPowerEvaluator.Share(report.RoomWatts, snap.Stats);
            return report;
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
