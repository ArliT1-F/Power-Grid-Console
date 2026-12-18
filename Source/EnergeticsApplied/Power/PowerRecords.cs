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
        /// <summary>Has a vanilla switch and belongs to the player. Final checks happen at action time.</summary>
        public bool Controllable;

        public bool IsActive => Electrical == DeviceElectricalState.Powered && CurrentWatts > 0.01f;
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
        public BatteryTrend Trend;
        /// <summary>Change rate in watts between the last two scans; null on the first observation.</summary>
        public float? TrendWatts;

        public float? Fraction => PowerNetworkStatistics.AggregateFraction(StoredWattDays, CapacityWattDays);
    }
}
