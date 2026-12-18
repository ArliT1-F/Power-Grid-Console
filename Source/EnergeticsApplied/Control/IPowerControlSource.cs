using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Something allowed to switch devices: the power management console (its whole network) or a
    /// circuit breaker (its own room on its own network). All switching goes through the same
    /// validator and controller whatever the source.
    /// </summary>
    public interface IPowerControlSource
    {
        Building SourceBuilding { get; }
        /// <summary>The source's current PowerNet, read live. Null when not wired in.</summary>
        PowerNet ControlNet { get; }
        /// <summary>True when the source can switch things right now (wired in, powered, valid placement).</summary>
        bool ControlsOnline { get; }
        /// <summary>
        /// Extra scope rule beyond network membership. The console needs the target's room to have a
        /// breaker and refuses anything outdoors; a breaker accepts only its own room. Returns Ok or why not.
        /// </summary>
        ControlCheck CheckScope(Building target);
    }
}
