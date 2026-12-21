using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Reads one PowerNet: its trader and battery component lists, which vanilla keeps current.
    /// It never writes to any game object and never walks the whole map. One instance per console;
    /// the only state kept between scans is the previous stored energy of each battery (by thing id)
    /// so the charge trend can be inferred.
    /// </summary>
    public sealed class PowerNetworkScanner
    {
        private readonly HashSet<Thing> seen = new HashSet<Thing>();
        private Dictionary<int, float> lastStored = new Dictionary<int, float>();
        private Dictionary<int, float> nextStored = new Dictionary<int, float>();
        private int lastTick = -1;
        private int lastNetworkId;
        private int version;

        public PowerNetworkSnapshot Scan(Building console, CompPowerTrader consolePower, int tick)
        {
            var snap = new PowerNetworkSnapshot { Tick = tick, Version = ++version };
            PowerNet net = consolePower?.PowerNet;
            if (console == null || !console.Spawned || net == null)
            {
                snap.Status = ConsoleStatus.Disconnected;
                ResetTrend();
                lastNetworkId = 0;
                return snap;
            }

            snap.NetworkId = RuntimeHelpers.GetHashCode(net);
            snap.TopologyChanged = lastNetworkId != 0 && lastNetworkId != snap.NetworkId;
            lastNetworkId = snap.NetworkId;
            bool consoleRunning = consolePower.PowerOn && !console.IsBrokenDown();
            snap.Status = consoleRunning ? ConsoleStatus.Online : ConsoleStatus.Unpowered;

            // The console is not listed as a device, but its own draw is real load on the network,
            // so it is counted in the totals to keep the balance identical to vanilla's.
            float consoleOutput = consolePower.PowerOutput;
            if (consolePower.PowerOn && Finite(consoleOutput)) snap.Stats.ConsumptionWatts += Math.Max(0f, -consoleOutput);
            else if (!consolePower.PowerOn && !console.IsBrokenDown() && FlickedOn(console))
            {
                snap.Stats.UnpoweredWantingCount++;
                float rated = consolePower.Props != null ? consolePower.Props.PowerConsumption : 0f;
                if (Finite(rated) && rated > 0f) snap.Stats.UnmetDemandWatts += rated;
            }

            ScanInto(net, console, snap, tick);
            ApplyRoomLinks(snap, net, console.Map);
            return snap;
        }

        /// <summary>
        /// Decides what the console may see and do for each device, from where it stands:
        /// outdoors, readings are visible but nothing is switchable from the console; inside an
        /// enclosed room, readings need a powered status beacon on this network and switching needs
        /// a circuit breaker on this network. Also builds the per-room summaries for the Rooms tab.
        /// </summary>
        private void ApplyRoomLinks(PowerNetworkSnapshot snap, PowerNet net, Map map)
        {
            PowerConsoleMapComponent rooms = map?.GetComponent<PowerConsoleMapComponent>();
            var byRoom = new Dictionary<int, PowerRoomSummary>();
            var roomRefs = new Dictionary<int, Room>();
            PowerNetworkStatistics stats = snap.Stats;

            for (int i = 0; i < snap.Devices.Count; i++)
            {
                PowerDeviceRecord d = snap.Devices[i];
                Room room = rooms?.EnclosedRoomOf(d.Building);
                PowerRoomSummary group;
                if (room == null)
                {
                    d.Placement = DevicePlacement.Outdoors;
                    d.RoomId = 0;
                    d.Monitored = true;
                    d.Controllable = false;
                    if (!byRoom.TryGetValue(0, out group))
                    {
                        group = new PowerRoomSummary { RoomId = 0, Outdoors = true };
                        byRoom[0] = group;
                    }
                }
                else
                {
                    d.Placement = DevicePlacement.Room;
                    d.RoomId = room.ID;
                    if (!byRoom.TryGetValue(room.ID, out group))
                    {
                        Building_CircuitBreaker breaker = rooms.BreakerFor(room, net);
                        group = new PowerRoomSummary
                        {
                            RoomId = room.ID,
                            HasBeacon = rooms.MonitorFor(room, net) != null,
                            HasBreaker = breaker != null,
                            Breaker = breaker
                        };
                        RoomPowerReport report = rooms.ReportFor(room, net);
                        if (report != null && group.HasBeacon) group.Status = report.Status;
                        byRoom[room.ID] = group;
                        roomRefs[room.ID] = room;
                    }
                    d.Monitored = group.HasBeacon;
                    d.Controllable = d.HasSwitch && group.HasBreaker;
                }

                group.DeviceCount++;
                if (d.Controllable) group.ControllableCount++;
                group.Watts += d.CurrentWatts;
                if (group.Monitored && (group.Biggest == null || d.CurrentWatts > group.Biggest.CurrentWatts)) group.Biggest = d;
                if (d.Controllable) stats.ControllableCount++; else stats.NonControllableCount++;
                if (!d.Monitored) stats.UnmonitoredCount++;
            }

            // Labels like "Workshop", "Workshop 2" from the vanilla room role, ordered by room id.
            var ids = new List<int>(roomRefs.Keys);
            ids.Sort();
            var roleCounts = new Dictionary<string, int>();
            foreach (int id in ids)
            {
                Room room = roomRefs[id];
                string role = room.Role != null ? room.Role.LabelCap.ToString() : "EA_Room_Unnamed".Translate().ToString();
                if (role.NullOrEmpty()) role = "EA_Room_Unnamed".Translate();
                int n;
                roleCounts.TryGetValue(role, out n);
                roleCounts[role] = ++n;
                byRoom[id].Label = n == 1 ? role : role + " " + n;
            }
            if (byRoom.ContainsKey(0)) byRoom[0].Label = "EA_Room_Outdoors".Translate();

            foreach (PowerRoomSummary g in byRoom.Values)
            {
                g.Share = RoomPowerEvaluator.Share(g.Watts, stats);
                if (g.Biggest != null && g.Biggest.CurrentWatts <= 0.5f) g.Biggest = null;
                if (!g.Monitored) g.Biggest = null;
            }
            for (int i = 0; i < snap.Devices.Count; i++)
            {
                PowerDeviceRecord d = snap.Devices[i];
                d.RoomLabel = byRoom[d.RoomId].Label;
            }

            // Rooms first (by label), outdoors last.
            snap.Rooms.AddRange(byRoom.Values);
            snap.Rooms.Sort((a, b) => a.Outdoors != b.Outdoors ? (a.Outdoors ? 1 : -1) : string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Scans a network for a source that is not a console (e.g. a circuit breaker). The snapshot
        /// status is Online whenever the net exists; <paramref name="exclude"/> is left out of the lists.
        /// </summary>
        public PowerNetworkSnapshot ScanNet(PowerNet net, Thing exclude, int tick)
        {
            var snap = new PowerNetworkSnapshot { Tick = tick, Version = ++version };
            if (net == null) { snap.Status = ConsoleStatus.Disconnected; return snap; }
            snap.NetworkId = RuntimeHelpers.GetHashCode(net);
            snap.Status = ConsoleStatus.Online;
            ScanInto(net, exclude, snap, tick);
            return snap;
        }

        private void ScanInto(PowerNet net, Thing exclude, PowerNetworkSnapshot snap, int tick)
        {
            seen.Clear();
            try
            {
                List<CompPowerTrader> traders = net.powerComps;
                for (int i = 0; i < traders.Count; i++)
                {
                    CompPowerTrader trader = traders[i];
                    Building building = trader?.parent as Building;
                    if (building == null || building == exclude || building.Destroyed || !building.Spawned) continue;
                    if (!seen.Add(building)) continue;
                    if (building is Building_StatusBeacon)
                    {
                        // Monitoring infrastructure: counted in the totals, not listed as a device.
                        float o = trader.PowerOutput;
                        if (trader.PowerOn && Finite(o)) snap.Stats.ConsumptionWatts += Math.Max(0f, -o);
                        continue;
                    }
                    if (IsGenerator(trader)) snap.Generators.Add(ReadGenerator(building, trader, snap.Stats));
                    else snap.Devices.Add(ReadDevice(building, trader, snap.Stats));
                }

                nextStored.Clear();
                int elapsed = lastTick >= 0 && tick > lastTick ? tick - lastTick : 0;
                List<CompPowerBattery> batteries = net.batteryComps;
                for (int i = 0; i < batteries.Count; i++)
                {
                    CompPowerBattery battery = batteries[i];
                    Building building = battery?.parent as Building;
                    if (building == null || building.Destroyed || !building.Spawned) continue;
                    snap.Batteries.Add(ReadBattery(building, battery, elapsed, snap.Stats));
                }
                // Swap so trend memory only holds batteries that still exist on this network.
                var swap = lastStored; lastStored = nextStored; nextStored = swap;
                lastTick = tick;
            }
            finally
            {
                seen.Clear();
            }
        }

        /// <summary>Forget battery history, e.g. after the console is disconnected or rewired.</summary>
        public void ResetTrend()
        {
            lastStored.Clear();
            nextStored.Clear();
            lastTick = -1;
        }

        /// <summary>
        /// A trader counts as a generator when it is a vanilla power plant, declares its output as a
        /// negative consumption in XML, or is producing power right now. The last case covers mods
        /// whose generators are declared as consumers and only produce at runtime (e.g. Rimatomics
        /// turbines and transformers), so their output is never missing from the generation total.
        /// </summary>
        private static bool IsGenerator(CompPowerTrader trader)
        {
            if (trader is CompPowerPlant) return true;
            if (trader.Props != null && trader.Props.PowerConsumption < 0f) return true;
            float output = trader.PowerOutput;
            return trader.PowerOn && Finite(output) && output > 0.01f;
        }

        /// <summary>
        /// Short-cycle storage that should not count as the colony's battery reserve, e.g. Rimatomics'
        /// pulsed power capacitors, which energy weapons drain in bursts. Matched by type name so no
        /// reference to the other mod is needed.
        /// </summary>
        private static bool IsCapacitor(CompPowerBattery battery)
        {
            return battery.GetType() != typeof(CompPowerBattery) && battery.GetType().Name.IndexOf("Capacitor", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static PowerDeviceRecord ReadDevice(Building building, CompPowerTrader trader, PowerNetworkStatistics stats)
        {
            CompFlickable flick = building.GetComp<CompFlickable>();
            var r = new PowerDeviceRecord
            {
                Building = building,
                ThingId = building.thingIDNumber,
                Label = building.LabelCap,
                Category = DeviceClassifier.Classify(building),
                Switch = flick == null ? DeviceSwitchState.NoSwitch : flick.SwitchIsOn ? DeviceSwitchState.On : DeviceSwitchState.Off,
                HasSwitch = flick != null && building.Faction == Faction.OfPlayer
            };

            float configured = trader.Props != null ? trader.Props.PowerConsumption : 0f;
            if (Finite(configured) && configured > 0f) r.ConfiguredWatts = configured;

            if (building.IsBrokenDown()) r.Electrical = DeviceElectricalState.BrokenDown;
            else r.Electrical = trader.PowerOn ? DeviceElectricalState.Powered : DeviceElectricalState.Unpowered;

            // Match vanilla's own accounting: a trader that is off contributes nothing.
            float output = trader.PowerOutput;
            r.CurrentWatts = trader.PowerOn && Finite(output) ? Math.Max(0f, -output) : 0f;

            stats.DeviceCount++;
            stats.ConsumptionWatts += r.CurrentWatts;
            if (r.IsActive) stats.ActiveDeviceCount++;
            if (r.Electrical == DeviceElectricalState.Unpowered && r.Switch != DeviceSwitchState.Off)
            {
                stats.UnpoweredWantingCount++;
                if (r.ConfiguredWatts.HasValue) stats.UnmetDemandWatts += r.ConfiguredWatts.Value;
            }
            return r;
        }

        private static PowerGeneratorRecord ReadGenerator(Building building, CompPowerTrader trader, PowerNetworkStatistics stats)
        {
            CompFlickable flick = building.GetComp<CompFlickable>();
            var r = new PowerGeneratorRecord
            {
                Building = building,
                ThingId = building.thingIDNumber,
                Label = building.LabelCap,
                Switch = flick == null ? DeviceSwitchState.NoSwitch : flick.SwitchIsOn ? DeviceSwitchState.On : DeviceSwitchState.Off
            };
            float configured = trader.Props != null ? trader.Props.PowerConsumption : 0f;
            if (Finite(configured) && configured < 0f) r.ConfiguredWatts = -configured;
            float output = trader.PowerOutput;
            r.CurrentWatts = trader.PowerOn && Finite(output) ? Math.Max(0f, output) : 0f;

            if (building.IsBrokenDown()) r.Status = GeneratorStatus.BrokenDown;
            else if (r.Switch == DeviceSwitchState.Off) r.Status = GeneratorStatus.SwitchedOff;
            else r.Status = r.CurrentWatts > 0.01f ? GeneratorStatus.Producing : GeneratorStatus.Idle;

            stats.GeneratorCount++;
            stats.GenerationWatts += r.CurrentWatts;
            return r;
        }

        private PowerBatteryRecord ReadBattery(Building building, CompPowerBattery battery, int elapsedTicks, PowerNetworkStatistics stats)
        {
            float stored = battery.StoredEnergy;
            float capacity = battery.Props != null ? battery.Props.storedEnergyMax : 0f;
            if (!Finite(stored) || stored < 0f) stored = 0f;
            if (!Finite(capacity) || capacity < 0f) capacity = 0f;

            var r = new PowerBatteryRecord
            {
                Building = building,
                ThingId = building.thingIDNumber,
                Label = building.LabelCap,
                StoredWattDays = stored,
                CapacityWattDays = capacity,
                StunnedByEmp = battery.StunnedByEMP,
                IsCapacitor = IsCapacitor(battery)
            };

            float previous;
            if (elapsedTicks > 0 && lastStored.TryGetValue(r.ThingId, out previous))
            {
                r.TrendWatts = PowerMath.TrendWatts(previous, stored, elapsedTicks);
                r.Trend = PowerMath.ClassifyTrend(r.TrendWatts.Value);
            }
            nextStored[r.ThingId] = stored;

            if (r.IsCapacitor)
            {
                stats.CapacitorCount++;
                stats.CapacitorStoredWattDays += stored;
                stats.CapacitorCapacityWattDays += capacity;
                return r;
            }
            stats.BatteryCount++;
            if (r.StunnedByEmp) stats.StunnedBatteryCount++;
            stats.StoredWattDays += stored;
            stats.CapacityWattDays += capacity;
            return r;
        }

        private static bool FlickedOn(Building building)
        {
            CompFlickable flick = building.GetComp<CompFlickable>();
            return flick == null || flick.SwitchIsOn;
        }

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
