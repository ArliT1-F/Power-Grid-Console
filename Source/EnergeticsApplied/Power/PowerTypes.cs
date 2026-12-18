namespace EnergeticsApplied
{
    /// <summary>Whether the console itself can see and act on a network.</summary>
    public enum ConsoleStatus
    {
        /// <summary>The console is not wired into any power network.</summary>
        Disconnected = 0,
        /// <summary>Wired in, but the console has no power (switched off, broken, or starved).</summary>
        Unpowered = 1,
        /// <summary>Wired in and powered. Controls are available.</summary>
        Online = 2
    }

    /// <summary>The position of a building's own on/off switch. Independent of whether it receives power.</summary>
    public enum DeviceSwitchState
    {
        NoSwitch = 0,
        On = 1,
        Off = 2
    }

    /// <summary>Whether a building is actually receiving electricity right now.</summary>
    public enum DeviceElectricalState
    {
        Powered = 0,
        Unpowered = 1,
        BrokenDown = 2
    }

    /// <summary>How the console's device list is grouped.</summary>
    public enum DeviceGrouping
    {
        None = 0,
        Category = 1,
        Room = 2
    }

    /// <summary>Whether a device stands outdoors or inside an enclosed room (walled, roofed or not).</summary>
    public enum DevicePlacement
    {
        Outdoors = 0,
        Room = 1
    }

    public enum DeviceCategory
    {
        Production = 0,
        Food,
        Research,
        Climate,
        Lighting,
        Security,
        Recreation,
        Medical,
        Utility,
        Other
    }

    public enum GeneratorStatus
    {
        Producing = 0,
        Idle,
        SwitchedOff,
        BrokenDown
    }

    /// <summary>Battery direction inferred from the change in stored energy between two scans.</summary>
    public enum BatteryTrend
    {
        Unknown = 0,
        Charging,
        Discharging,
        Steady
    }
}
