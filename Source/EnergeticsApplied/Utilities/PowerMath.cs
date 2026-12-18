namespace EnergeticsApplied
{
    /// <summary>Pure arithmetic shared by the scanner and the tests. No game references.</summary>
    public static class PowerMath
    {
        /// <summary>Game ticks in one in-game day (matches Verse.GenDate.TicksPerDay).</summary>
        public const int TicksPerDay = 60000;

        /// <summary>Below this rate (watts) a battery is considered steady; vanilla self-discharge is 5 W.</summary>
        public const float TrendDeadbandWatts = 10f;

        /// <summary>Average rate in watts implied by a change in watt-days over a tick interval.</summary>
        public static float TrendWatts(float previousWattDays, float currentWattDays, int elapsedTicks)
        {
            if (elapsedTicks <= 0) return 0f;
            return (currentWattDays - previousWattDays) * TicksPerDay / elapsedTicks;
        }

        public static BatteryTrend ClassifyTrend(float watts)
        {
            if (watts > TrendDeadbandWatts) return BatteryTrend.Charging;
            if (watts < -TrendDeadbandWatts) return BatteryTrend.Discharging;
            return BatteryTrend.Steady;
        }
    }
}
