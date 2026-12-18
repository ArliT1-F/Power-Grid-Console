namespace EnergeticsApplied
{
    public enum AlertSeverity
    {
        Information = 0,
        Warning = 1,
        Critical = 2
    }

    public enum PowerAlertType
    {
        PowerDeficit = 0,
        LowBattery = 1,
        CriticalBattery = 2,
        NetworkDisconnected = 3,
        InsufficientGeneration = 4
    }

    /// <summary>One episode of a condition: when it started, what it looked like, and when it ended.</summary>
    public sealed class PowerAlert
    {
        public PowerAlertType Type;
        public AlertSeverity Severity;
        public int StartTick;
        /// <summary>-1 while the condition is still active.</summary>
        public int EndTick = -1;
        /// <summary>Short live description, updated at each evaluation while active.</summary>
        public string Detail;
        /// <summary>Network id at the time the alert started (0 for disconnection).</summary>
        public int NetworkId;
        /// <summary>True when the episode ended without a player-facing recovery (e.g. alerts were disabled).</summary>
        public bool EndedQuietly;

        public bool Active => EndTick < 0;

        public static AlertSeverity SeverityOf(PowerAlertType type)
        {
            switch (type)
            {
                case PowerAlertType.PowerDeficit:
                case PowerAlertType.CriticalBattery: return AlertSeverity.Critical;
                default: return AlertSeverity.Warning;
            }
        }

        public static string TitleKey(PowerAlertType type) => "EA_Alert_" + type;
        public static string DescriptionKey(PowerAlertType type) => "EA_Alert_" + type + "_Desc";
    }

    /// <summary>Settings the alert manager needs, decoupled from ModSettings for testability.</summary>
    public struct AlertThresholds
    {
        public bool AlertsEnabled;
        public float LowBatteryFraction;
        public float CriticalBatteryFraction;
        public bool DeficitWarningsEnabled;
        public int SustainTicks;
    }

    public enum AlertEventKind
    {
        Started = 0,
        Resolved = 1
    }

    /// <summary>A transition the notifier may show to the player.</summary>
    public struct AlertEvent
    {
        public AlertEventKind Kind;
        public PowerAlert Alert;
    }
}
