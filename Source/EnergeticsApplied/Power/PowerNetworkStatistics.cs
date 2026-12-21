namespace EnergeticsApplied
{
    /// <summary>Aggregate figures for one network. Pure data so it can be tested without the game.</summary>
    public sealed class PowerNetworkStatistics
    {
        /// <summary>Measured generation in watts (only generators that are currently on).</summary>
        public float GenerationWatts;
        /// <summary>Measured consumption in watts (only consumers currently drawing power).</summary>
        public float ConsumptionWatts;
        /// <summary>Configured draw of consumers that want power but are not getting it.</summary>
        public float UnmetDemandWatts;
        public float StoredWattDays;
        public float CapacityWattDays;

        public int DeviceCount;
        public int ControllableCount;
        public int NonControllableCount;
        public int ActiveDeviceCount;
        public int UnpoweredWantingCount;
        /// <summary>Devices in rooms without a powered status beacon: their readings are hidden from the console.</summary>
        public int UnmonitoredCount;
        public int GeneratorCount;
        public int BatteryCount;
        public int StunnedBatteryCount;
        /// <summary>Capacitor-type storage, reported separately from the battery reserve.</summary>
        public int CapacitorCount;
        public float CapacitorStoredWattDays;
        public float CapacitorCapacityWattDays;

        public float NetWatts => GenerationWatts - ConsumptionWatts;

        /// <summary>Consumption plus the configured demand that is currently unmet.</summary>
        public float DemandWatts => ConsumptionWatts + UnmetDemandWatts;

        /// <summary>Total stored / total capacity. Null when the network has no storage capacity.</summary>
        public float? StorageFraction => AggregateFraction(StoredWattDays, CapacityWattDays);

        /// <summary>
        /// Aggregate charge. Deliberately the ratio of sums, never the mean of per-battery
        /// percentages, so one small full battery cannot mask several large empty ones.
        /// </summary>
        public static float? AggregateFraction(float stored, float capacity)
        {
            if (!(capacity > 0f) || float.IsInfinity(capacity)) return null;
            float f = stored / capacity;
            if (float.IsNaN(f)) return null;
            return f < 0f ? 0f : f > 1f ? 1f : f;
        }
    }
}
