using System.Collections.Generic;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Tally of one bulk operation, shown to the player afterwards.</summary>
    public sealed class BulkOperationResult
    {
        public bool TargetOn;
        public int Requested;
        public int Switched;
        public int AlreadyInState;
        public int Skipped;
        public int Failed;
        /// <summary>Skip reasons with counts, for the result summary.</summary>
        public readonly Dictionary<ControlCheck, int> SkipReasons = new Dictionary<ControlCheck, int>();
    }

    /// <summary>
    /// Applies one switch state to many devices by calling the single-device controller for each,
    /// so every target goes through the same validation (existence, ownership, network membership).
    /// </summary>
    public static class PowerBulkController
    {
        public static BulkOperationResult Apply(IPowerControlSource source, IEnumerable<Building> targets, bool on, List<Building> switchedOut = null)
        {
            var result = new BulkOperationResult { TargetOn = on };
            var done = new HashSet<Building>();
            foreach (Building target in targets)
            {
                if (target != null && !done.Add(target)) continue;
                result.Requested++;
                SwitchOutcome outcome = PowerDeviceController.SetSwitch(source, target, on);
                switch (outcome.Result)
                {
                    case SwitchResult.Switched: result.Switched++; switchedOut?.Add(target); break;
                    case SwitchResult.AlreadyInState: result.AlreadyInState++; break;
                    case SwitchResult.Refused:
                        result.Skipped++;
                        int n;
                        result.SkipReasons.TryGetValue(outcome.Check, out n);
                        result.SkipReasons[outcome.Check] = n + 1;
                        break;
                    default: result.Failed++; break;
                }
            }
            (source as Building_PowerManagementConsole)?.Monitor?.RequestRefresh();
            return result;
        }
    }
}
