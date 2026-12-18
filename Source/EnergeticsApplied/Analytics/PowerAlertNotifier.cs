using System.Collections.Generic;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Turns alert transitions into on-screen messages. Exactly one message per transition.</summary>
    public static class PowerAlertNotifier
    {
        public static void Notify(Building_PowerManagementConsole console, List<AlertEvent> events)
        {
            EnergeticsSettings settings = EnergeticsAppliedMod.Settings;
            for (int i = 0; i < events.Count; i++)
            {
                AlertEvent e = events[i];
                string title = PowerAlert.TitleKey(e.Alert.Type).Translate();
                if (e.Kind == AlertEventKind.Started)
                {
                    MessageTypeDef type = e.Alert.Severity == AlertSeverity.Critical ? MessageTypeDefOf.ThreatSmall : MessageTypeDefOf.NegativeEvent;
                    Messages.Message("EA_Message_Started".Translate(title.Named("ALERT"), console.LabelCap.Named("CONSOLE")),
                        new LookTargets(console), type);
                }
                else if (settings.RecoveryNotificationsEnabled)
                {
                    Messages.Message("EA_Message_Resolved".Translate(title.Named("ALERT"), console.LabelCap.Named("CONSOLE")),
                        new LookTargets(console), MessageTypeDefOf.PositiveEvent);
                }
            }
        }

        /// <summary>Human-readable live detail for an alert row.</summary>
        public static string DetailText(PowerAlert alert)
        {
            if (alert.Detail.NullOrEmpty()) return PowerAlert.DescriptionKey(alert.Type).Translate();
            switch (alert.Type)
            {
                case PowerAlertType.PowerDeficit:
                    string[] parts = alert.Detail.Split('|');
                    if (parts.Length == 2)
                        return "EA_AlertDetail_PowerDeficit".Translate(parts[0].Named("COUNT"), parts[1].Named("WATTS"));
                    break;
                case PowerAlertType.InsufficientGeneration:
                    return "EA_AlertDetail_InsufficientGeneration".Translate(alert.Detail.Named("WATTS"));
                case PowerAlertType.LowBattery:
                case PowerAlertType.CriticalBattery:
                    return "EA_AlertDetail_Battery".Translate(alert.Detail.Named("PERCENT"));
            }
            return PowerAlert.DescriptionKey(alert.Type).Translate();
        }
    }
}
