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

        // ---------------- rooms: beacons monitor, breakers control ----------------

        /// <summary>
        /// A room counts when it is enclosed by walls and doors (it may be unroofed, so a walled
        /// compound counts). Anything else is "outdoors".
        /// </summary>
        public static bool IsEnclosed(Room room) => room != null && room.ProperRoom && !room.IsDoorway;

        /// <summary>The enclosed room a thing stands in, or null when it is outdoors.</summary>
        public Room EnclosedRoomOf(Thing thing)
        {
            if (thing == null || !thing.Spawned || thing.Map != map) return null;
            Room room = thing.Position.GetRoom(map);
            return IsEnclosed(room) ? room : null;
        }

        private sealed class RoomLinks
        {
            public readonly List<Building_StatusBeacon> Beacons = new List<Building_StatusBeacon>();
            public readonly List<Building_CircuitBreaker> Breakers = new List<Building_CircuitBreaker>();
        }

        private readonly Dictionary<Room, RoomLinks> links = new Dictionary<Room, RoomLinks>();
        private readonly Dictionary<(Room, PowerNet), RoomPowerReport> reports = new Dictionary<(Room, PowerNet), RoomPowerReport>();
        private int linksTick = -1;

        /// <summary>Rebuilds which beacons and breakers stand in which rooms (at most once per tick).</summary>
        private void EnsureLinks()
        {
            int tick = Find.TickManager.TicksGame;
            if (linksTick == tick) return;
            linksTick = tick;
            links.Clear();
            breakers.RemoveAll(b => b == null || b.Destroyed || !b.Spawned || b.Map != map);
            beacons.RemoveAll(b => b == null || b.Destroyed || !b.Spawned || b.Map != map);
            for (int i = 0; i < beacons.Count; i++)
            {
                Room room = EnclosedRoomOf(beacons[i]);
                if (room != null) LinksFor(room).Beacons.Add(beacons[i]);
            }
            for (int i = 0; i < breakers.Count; i++)
            {
                Room room = EnclosedRoomOf(breakers[i]);
                if (room != null) LinksFor(room).Breakers.Add(breakers[i]);
            }
        }

        private RoomLinks LinksFor(Room room)
        {
            RoomLinks l;
            if (!links.TryGetValue(room, out l)) { l = new RoomLinks(); links[room] = l; }
            return l;
        }

        /// <summary>A powered beacon on <paramref name="net"/> mounted in the room, or null.</summary>
        public Building_StatusBeacon MonitorFor(Room room, PowerNet net)
        {
            if (room == null || net == null) return null;
            EnsureLinks();
            RoomLinks l;
            if (!links.TryGetValue(room, out l)) return null;
            for (int i = 0; i < l.Beacons.Count; i++)
                if (l.Beacons[i].IsLit && l.Beacons[i].PowerNet == net) return l.Beacons[i];
            return null;
        }

        /// <summary>Any beacon in the room, powered or not (for the Rooms tab's "beacon present" mark).</summary>
        public bool HasBeacon(Room room)
        {
            if (room == null) return false;
            EnsureLinks();
            RoomLinks l;
            return links.TryGetValue(room, out l) && l.Beacons.Count > 0;
        }

        /// <summary>A circuit breaker on <paramref name="net"/> standing in the room, or null.</summary>
        public Building_CircuitBreaker BreakerFor(Room room, PowerNet net)
        {
            if (room == null || net == null) return null;
            EnsureLinks();
            RoomLinks l;
            if (!links.TryGetValue(room, out l)) return null;
            for (int i = 0; i < l.Breakers.Count; i++)
                if (l.Breakers[i].ControlNet == net) return l.Breakers[i];
            return null;
        }

        /// <summary>The last evaluated report for a room on a network, or null when it has none.</summary>
        public RoomPowerReport ReportFor(Room room, PowerNet net)
        {
            if (room == null || net == null) return null;
            RoomPowerReport r;
            return reports.TryGetValue((room, net), out r) ? r : null;
        }

        /// <summary>Re-evaluates rooms now (after a player action).</summary>
        public void RefreshBreaker(Building_CircuitBreaker breaker)
        {
            RefreshRooms(Find.TickManager.TicksGame);
        }

        /// <summary>
        /// Builds one report per (room, network) that has a beacon or a breaker, marks the
        /// biggest-consuming monitored room per network, then updates breakers and beacons.
        /// Each PowerNet is scanned at most once per tick, however many rooms share it.
        /// </summary>
        private void RefreshRooms(int tick)
        {
            EnsureLinks();
            if (netCacheTick != tick) { netCache.Clear(); netCacheTick = tick; }
            reports.Clear();
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            float low = settings.LowBatteryPercent / 100f, crit = settings.CriticalBatteryPercent / 100f;

            foreach (KeyValuePair<Room, RoomLinks> kv in links)
            {
                foreach (Building_StatusBeacon b in kv.Value.Beacons) EnsureReport(kv.Key, b.PowerNet, tick);
                foreach (Building_CircuitBreaker b in kv.Value.Breakers) EnsureReport(kv.Key, b.ControlNet, tick);
            }

            // Status needs a beacon (monitoring). The biggest monitored room per network always counts.
            foreach (RoomPowerReport r in reports.Values)
            {
                if (!r.Monitored) { r.Status = RoomPowerStatus.Unknown; continue; }
                bool top = true;
                foreach (RoomPowerReport o in reports.Values)
                {
                    if (o == r || !o.Monitored || o.NetworkId != r.NetworkId) continue;
                    if (o.RoomWatts > r.RoomWatts || (o.RoomWatts == r.RoomWatts && o.RoomId < r.RoomId)) { top = false; break; }
                }
                r.IsTopRoom = top;
                r.Status = RoomPowerEvaluator.Evaluate(r.Network, r.RoomWatts, r.StarvedCount, top, low, crit);
            }

            for (int i = 0; i < breakers.Count; i++)
            {
                Building_CircuitBreaker b = breakers[i];
                breakers[i].UpdateReport(ReportFor(EnclosedRoomOf(b), b.ControlNet) ?? new RoomPowerReport { Tick = tick, Connected = b.ControlNet != null });
            }
            for (int i = 0; i < beacons.Count; i++)
            {
                Building_StatusBeacon b = beacons[i];
                Room room = EnclosedRoomOf(b);
                b.UpdateStatus(ReportFor(room, b.PowerNet), BreakerFor(room, b.PowerNet));
            }
        }

        private void EnsureReport(Room room, PowerNet net, int tick)
        {
            if (net == null || reports.ContainsKey((room, net))) return;
            PowerNetworkSnapshot snap;
            if (!netCache.TryGetValue(net, out snap))
            {
                snap = roomScanner.ScanNet(net, null, tick);
                netCache[net] = snap;
            }
            var report = new RoomPowerReport
            {
                Tick = tick,
                Enclosed = true,
                Connected = true,
                RoomId = room.ID,
                NetworkId = snap.NetworkId,
                Network = snap.Stats,
                Monitored = MonitorFor(room, net) != null,
                HasBreaker = BreakerFor(room, net) != null
            };
            for (int i = 0; i < snap.Devices.Count; i++)
            {
                PowerDeviceRecord d = snap.Devices[i];
                if (d.Building == null || d.Building is Building_StatusBeacon || EnclosedRoomOf(d.Building) != room) continue;
                report.Devices.Add(d);
                report.RoomWatts += d.CurrentWatts;
                if (d.Electrical == DeviceElectricalState.Unpowered && d.Switch != DeviceSwitchState.Off) report.StarvedCount++;
            }
            report.Share = RoomPowerEvaluator.Share(report.RoomWatts, snap.Stats);
            reports[(room, net)] = report;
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
