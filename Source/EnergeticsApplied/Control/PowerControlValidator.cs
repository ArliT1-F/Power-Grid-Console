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
        NotInRoom,
        Outdoors,
        NoBreaker,
        NoSwitch,
        NotPlayerOwned
    }

    /// <summary>
    /// Re-checks every precondition against live game state immediately before a switch.
    /// Snapshots can be up to one monitoring interval old, so they are never trusted for this.
    /// </summary>
    public static class PowerControlValidator
    {
        public static ControlCheck Validate(IPowerControlSource source, Building target)
        {
            Building self = source?.SourceBuilding;
            if (self == null || self.Destroyed || !self.Spawned || !source.ControlsOnline) return ControlCheck.ConsoleOffline;
            PowerNet net = source.ControlNet;
            if (net == null) return ControlCheck.ConsoleOffline;

            if (target == null || target.Destroyed || !target.Spawned || target.Map != self.Map) return ControlCheck.TargetMissing;
            if (target == self) return ControlCheck.IsConsole;
            if (!IsOnNetwork(target, net)) return ControlCheck.NotOnNetwork;
            ControlCheck scope = source.CheckScope(target);
            if (scope != ControlCheck.Ok) return scope;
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
