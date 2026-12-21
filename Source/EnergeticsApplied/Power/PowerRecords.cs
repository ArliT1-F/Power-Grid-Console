using Verse;

namespace EnergeticsApplied
{
    /// <summary>One consumer on the console's network, captured at scan time.</summary>
    public sealed class PowerDeviceRecord
    {
        /// <summary>Runtime reference only. Revalidated before every control action; never saved.</summary>
        public Building Building;
        public int ThingId;
        public string Label;
        public DeviceCategory Category;
        /// <summary>Measured draw in watts right now (0 when not powered).</summary>
        public float CurrentWatts;
        /// <summary>Configured draw from the def, when the building declares one.</summary>
        public float? ConfiguredWatts;
        public DeviceSwitchState Switch;
        public DeviceElectricalState Electrical;
        /// <summary>Has a vanilla switch and belongs to the player.</summary>
        public bool HasSwitch;
        /// <summary>
        /// The console may switch it: it has a switch AND stands in an enclosed room with a circuit
        /// breaker on the same network. Re-checked at action time.
        /// </summary>
        public bool Controllable;

        /// <summary>Where the device stands, which decides what the console can see and do.</summary>
        public DevicePlacement Placement = DevicePlacement.Outdoors;
        /// <summary>Room id (0 outdoors) and a display label such as "Workshop 2".</summary>
        public int RoomId;
        public string RoomLabel;
        /// <summary>
        /// Readings (draw, powered state) are visible to the console: always outdoors, and inside a
        /// room only when a powered status beacon on the same network is mounted there.
        /// </summary>
        public bool Monitored = true;

        public bool IsActive => Electrical == DeviceElectricalState.Powered && CurrentWatts > 0.01f;

        /// <summary>Draw as the console may show it: null when the room is unmonitored.</summary>
        public float? VisibleWatts => Monitored ? CurrentWatts : (float?)null;
    }

    /// <summary>One room (or the outdoors) on the console's network, as the Rooms tab shows it.</summary>
    public sealed class PowerRoomSummary
    {
        public int RoomId;
        public string Label;
        public bool Outdoors;
        public bool HasBeacon;
        public bool HasBreaker;
        /// <summary>Runtime reference to the breaker that controls this room (null when none). Never saved.</summary>
        public Building Breaker;
        public int DeviceCount;
        public int ControllableCount;
        public float Watts;
        public float Share;
        public PowerDeviceRecord Biggest;
        public RoomPowerStatus Status = RoomPowerStatus.Unknown;

        /// <summary>Draw readings are visible for this group.</summary>
        public bool Monitored => Outdoors || HasBeacon;
    }

    public sealed class PowerGeneratorRecord
    {
        public Building Building;
        public int ThingId;
        public string Label;
        public float CurrentWatts;
        /// <summary>Configured peak output, when the def declares one (negative consumption in XML).</summary>
        public float? ConfiguredWatts;
        public GeneratorStatus Status;
        public DeviceSwitchState Switch;
    }

    public sealed class PowerBatteryRecord
    {
        public Building Building;
        public int ThingId;
        public string Label;
        public float StoredWattDays;
        public float CapacityWattDays;
        public bool StunnedByEmp;
        /// <summary>Burst storage (e.g. Rimatomics PPC): listed, but kept out of the battery reserve and alerts.</summary>
        public bool IsCapacitor;
        public BatteryTrend Trend;
        /// <summary>Change rate in watts between the last two scans; null on the first observation.</summary>
        public float? TrendWatts;

        public float? Fraction => PowerNetworkStatistics.AggregateFraction(StoredWattDays, CapacityWattDays);
    }
}
