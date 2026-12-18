namespace EnergeticsApplied
{
    public enum RoomPowerStatus
    {
        /// <summary>No breaker in the room, not an enclosed room, or not wired in.</summary>
        Unknown = 0,
        Normal = 1,
        Warning = 2,
        Critical = 3
    }

    /// <summary>
    /// Decides how a room should be flagged, given its network's totals and the room's own load.
    /// A room is flagged only when the network is in trouble AND the room matters to that trouble:
    /// it is the biggest consumer among rooms with breakers, it uses at least
    /// <see cref="ShareThreshold"/> of the network's consumption, or (for a critical deficit) its own
    /// devices are being starved. Pure logic, covered by the offline tests.
    /// </summary>
    public static class RoomPowerEvaluator
    {
        public const float ShareThreshold = 0.25f;

        public static AlertSeverity? NetworkSeverity(PowerNetworkStatistics net, float lowFraction, float criticalFraction)
        {
            float? storage = net.StorageFraction;
            if (PowerAlertManager.IsPowerDeficit(net) || (storage.HasValue && storage.Value < criticalFraction)) return AlertSeverity.Critical;
            if (PowerAlertManager.IsInsufficientGeneration(net) || (storage.HasValue && storage.Value < lowFraction)) return AlertSeverity.Warning;
            return null;
        }

        public static float Share(float roomWatts, PowerNetworkStatistics net)
        {
            return net.ConsumptionWatts > 0.5f ? roomWatts / net.ConsumptionWatts : 0f;
        }

        public static RoomPowerStatus Evaluate(PowerNetworkStatistics net, float roomWatts, int roomStarved, bool isTopRoom,
            float lowFraction, float criticalFraction)
        {
            AlertSeverity? severity = NetworkSeverity(net, lowFraction, criticalFraction);
            if (!severity.HasValue) return RoomPowerStatus.Normal;
            bool significant = (isTopRoom && roomWatts > 0.5f) || Share(roomWatts, net) >= ShareThreshold;
            if (severity.Value == AlertSeverity.Critical && (significant || roomStarved > 0)) return RoomPowerStatus.Critical;
            if (significant) return RoomPowerStatus.Warning;
            return RoomPowerStatus.Normal;
        }
    }

    /// <summary>What a circuit breaker knows about its room after the last scan. Never saved.</summary>
    public sealed class RoomPowerReport
    {
        public static readonly RoomPowerReport None = new RoomPowerReport();

        public int Tick = -1;
        public RoomPowerStatus Status = RoomPowerStatus.Unknown;
        public bool Enclosed;
        public bool Connected;
        /// <summary>A powered status beacon on this network is mounted in the room: readings are trustworthy.</summary>
        public bool Monitored;
        /// <summary>A circuit breaker on this network stands in the room.</summary>
        public bool HasBreaker;
        public int RoomId;
        public int NetworkId;
        public float RoomWatts;
        public float Share;
        public int StarvedCount;
        public bool IsTopRoom;
        public readonly System.Collections.Generic.List<PowerDeviceRecord> Devices = new System.Collections.Generic.List<PowerDeviceRecord>();
        public PowerNetworkStatistics Network = new PowerNetworkStatistics();
    }
}
