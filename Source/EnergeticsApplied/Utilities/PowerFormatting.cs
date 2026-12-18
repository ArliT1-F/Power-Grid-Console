using System;
using System.Globalization;

namespace EnergeticsApplied
{
    /// <summary>Culture-stable number formatting for watts, watt-days and percentages.</summary>
    public static class PowerFormatting
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string Watts(float watts)
        {
            if (float.IsNaN(watts) || float.IsInfinity(watts)) return "—";
            float abs = Math.Abs(watts);
            if (abs >= 10000f) return (watts / 1000f).ToString("0.0", Inv) + " kW";
            return watts.ToString("#,0", Inv) + " W";
        }

        /// <summary>Signed balance with an explicit plus sign for surpluses.</summary>
        public static string SignedWatts(float watts)
        {
            string text = Watts(watts);
            return watts > 0.5f ? "+" + text : text;
        }

        public static string WattDays(float wattDays)
        {
            if (float.IsNaN(wattDays) || float.IsInfinity(wattDays)) return "—";
            return wattDays.ToString(wattDays < 100f ? "0.0" : "#,0", Inv) + " Wd";
        }

        /// <summary>Formats a 0..1 fraction as a whole percentage.</summary>
        public static string Percent(float fraction)
        {
            if (float.IsNaN(fraction) || float.IsInfinity(fraction)) return "—";
            return (fraction * 100f).ToString("0", Inv) + "%";
        }
    }
}
