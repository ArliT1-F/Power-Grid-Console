using System.Collections.Generic;
using System.Text;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Vanilla right-hand alert listing consoles with an active critical condition. State-based by
    /// nature: it shows while the condition holds and disappears when it clears.
    /// </summary>
    public class Alert_PowerConsoleCritical : Alert_Critical
    {
        private readonly List<Thing> culprits = new List<Thing>();

        public Alert_PowerConsoleCritical()
        {
            defaultLabel = "EA_VanillaAlert_Critical".Translate();
        }

        public override AlertReport GetReport()
        {
            ConsoleAlertQuery.Collect(AlertSeverity.Critical, culprits);
            return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
        }

        public override TaggedString GetExplanation() => ConsoleAlertQuery.Explain(AlertSeverity.Critical);
    }

    /// <summary>Vanilla right-hand alert for warning-level console conditions.</summary>
    public class Alert_PowerConsoleWarning : Alert
    {
        private readonly List<Thing> culprits = new List<Thing>();

        public Alert_PowerConsoleWarning()
        {
            defaultLabel = "EA_VanillaAlert_Warning".Translate();
            defaultPriority = AlertPriority.Medium;
        }

        public override AlertReport GetReport()
        {
            ConsoleAlertQuery.Collect(AlertSeverity.Warning, culprits);
            return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
        }

        public override TaggedString GetExplanation() => ConsoleAlertQuery.Explain(AlertSeverity.Warning);
    }

    internal static class ConsoleAlertQuery
    {
        private static readonly List<PowerAlert> Scratch = new List<PowerAlert>();

        /// <summary>Primary consoles whose highest active severity is exactly <paramref name="severity"/>.</summary>
        public static void Collect(AlertSeverity severity, List<Thing> into)
        {
            into.Clear();
            if (!EnergeticsAppliedMod.Settings.AlertsEnabled) return;
            List<Map> maps = Find.Maps;
            for (int m = 0; m < maps.Count; m++)
            {
                PowerConsoleMapComponent comp = maps[m].GetComponent<PowerConsoleMapComponent>();
                if (comp == null) continue;
                IReadOnlyList<CompPowerNetworkMonitor> monitors = comp.Monitors;
                for (int i = 0; i < monitors.Count; i++)
                {
                    CompPowerNetworkMonitor monitor = monitors[i];
                    if (monitor?.parent == null || !monitor.parent.Spawned) continue;
                    AlertSeverity? worst = monitor.Alerts.HighestActiveSeverity;
                    if (worst != severity || !comp.IsPrimaryFor(monitor)) continue;
                    into.Add(monitor.parent);
                }
            }
        }

        public static TaggedString Explain(AlertSeverity severity)
        {
            var sb = new StringBuilder();
            sb.Append(("EA_VanillaAlert_" + severity + "_Desc").Translate());
            var consoles = new List<Thing>();
            Collect(severity, consoles);
            for (int c = 0; c < consoles.Count; c++)
            {
                var monitor = ((ThingWithComps)consoles[c]).GetComp<CompPowerNetworkMonitor>();
                Scratch.Clear();
                monitor.Alerts.CollectActive(Scratch);
                sb.AppendLine().AppendLine();
                sb.Append(consoles[c].LabelCap);
                for (int i = 0; i < Scratch.Count; i++)
                    sb.AppendLine().Append("  - ").Append(PowerAlert.TitleKey(Scratch[i].Type).Translate()).Append(": ")
                      .Append(PowerAlertNotifier.DetailText(Scratch[i]));
            }
            return sb.ToString();
        }
    }
}
