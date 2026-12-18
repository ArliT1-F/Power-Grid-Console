using System.Collections.Generic;
using System.Text;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Player-facing text for switch results, shared by the console and circuit breakers.</summary>
    public static class BulkSummary
    {
        public static string Describe(BulkOperationResult r)
        {
            var sb = new StringBuilder();
            sb.Append((r.TargetOn ? "EA_Bulk_SummaryOn" : "EA_Bulk_SummaryOff").Translate(r.Switched.Named("COUNT")));
            if (r.AlreadyInState > 0) sb.Append("  ·  ").Append("EA_Bulk_Already".Translate(r.AlreadyInState.Named("COUNT")));
            if (r.Skipped > 0)
            {
                sb.Append("  ·  ").Append("EA_Bulk_Skipped".Translate(r.Skipped.Named("COUNT"))).Append(" (");
                bool first = true;
                foreach (KeyValuePair<ControlCheck, int> kv in r.SkipReasons)
                {
                    if (!first) sb.Append(", ");
                    sb.Append(PowerControlValidator.LabelKey(kv.Key).Translate()).Append(" ×").Append(kv.Value);
                    first = false;
                }
                sb.Append(")");
            }
            if (r.Failed > 0) sb.Append("  ·  ").Append("EA_Bulk_Failed".Translate(r.Failed.Named("COUNT")));
            return sb.ToString();
        }

        public static string DescribeFailure(string label, SwitchOutcome o)
        {
            string reason = o.Result == SwitchResult.Refused
                ? PowerControlValidator.LabelKey(o.Check).Translate().ToString()
                : PowerDeviceController.LabelKey(o.Result).Translate().ToString();
            return "EA_Devices_SwitchFailed".Translate(label.Named("DEVICE"), reason.Named("REASON"));
        }
    }
}
