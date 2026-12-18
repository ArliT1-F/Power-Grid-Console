using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    public enum ControlCheck
    {
        Ok = 0,
        ConsoleOffline,
        TargetMissing,
        IsConsole,
        NotOnNetwork,
        NoSwitch,
        NotPlayerOwned
    }

    /// <summary>
    /// Re-checks every precondition against live game state immediately before a switch.
    /// Snapshots can be up to one monitoring interval old, so they are never trusted for this.
    /// </summary>
    public static class PowerControlValidator
    {
        public static ControlCheck Validate(Building_PowerManagementConsole console, Building target)
        {
            if (console == null || console.Destroyed || !console.Spawned) return ControlCheck.ConsoleOffline;
            CompPowerTrader consolePower = console.PowerTrader;
            PowerNet net = consolePower?.PowerNet;
            if (net == null || !consolePower.PowerOn || console.IsBrokenDown()) return ControlCheck.ConsoleOffline;

            if (target == null || target.Destroyed || !target.Spawned || target.Map != console.Map) return ControlCheck.TargetMissing;
            if (target == console) return ControlCheck.IsConsole;
            if (!IsOnNetwork(target, net)) return ControlCheck.NotOnNetwork;
            if (target.GetComp<CompFlickable>() == null) return ControlCheck.NoSwitch;
            if (target.Faction != Faction.OfPlayer) return ControlCheck.NotPlayerOwned;
            return ControlCheck.Ok;
        }

        /// <summary>True only if one of the target's own power components belongs to this exact network.</summary>
        public static bool IsOnNetwork(Building target, PowerNet net)
        {
            var comps = target.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                if (comps[i] is CompPower power && power.PowerNet == net) return true;
            }
            return false;
        }

        public static string LabelKey(ControlCheck check) => "EA_Check_" + check;
    }
}
