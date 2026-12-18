using System.Collections.Generic;

namespace EnergeticsApplied
{
    /// <summary>
    /// Immutable-by-convention view of one console's network at one tick. The UI and the alert
    /// manager read this instead of touching the electrical system. Never serialized.
    /// </summary>
    public sealed class PowerNetworkSnapshot
    {
        public static readonly PowerNetworkSnapshot Empty = new PowerNetworkSnapshot();

        public int Tick = -1;
        /// <summary>Increments with every scan of the owning console; the UI caches on it.</summary>
        public int Version;
        public ConsoleStatus Status = ConsoleStatus.Disconnected;
        /// <summary>
        /// Opaque id of the PowerNet instance that was scanned. Vanilla rebuilds PowerNet objects on
        /// every topology change, so a different id means the network was rewired.
        /// </summary>
        public int NetworkId;
        public bool TopologyChanged;

        public List<PowerDeviceRecord> Devices = new List<PowerDeviceRecord>();
        public List<PowerGeneratorRecord> Generators = new List<PowerGeneratorRecord>();
        public List<PowerBatteryRecord> Batteries = new List<PowerBatteryRecord>();
        public PowerNetworkStatistics Stats = new PowerNetworkStatistics();
        /// <summary>Rooms with devices on this network, plus an outdoors entry, for the Rooms tab.</summary>
        public List<PowerRoomSummary> Rooms = new List<PowerRoomSummary>();

        public bool IsConnected => Status != ConsoleStatus.Disconnected;
        public bool ControlsAvailable => Status == ConsoleStatus.Online;
    }
}
