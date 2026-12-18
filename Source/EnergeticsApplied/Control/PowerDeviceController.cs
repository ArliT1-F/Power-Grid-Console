using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    public enum SwitchResult
    {
        Switched = 0,
        AlreadyInState,
        Refused,
        NoUsableToggle,
        AmbiguousToggle,
        Failed,
        VerificationFailed
    }

    public struct SwitchOutcome
    {
        public SwitchResult Result;
        /// <summary>Why the validator refused, when Result is Refused.</summary>
        public ControlCheck Check;

        public bool Succeeded => Result == SwitchResult.Switched || Result == SwitchResult.AlreadyInState;
    }

    /// <summary>
    /// The only code in the mod that changes a building's power state, and it does so only through
    /// vanilla's CompFlickable — never by writing CompPowerTrader.PowerOn.
    ///
    /// CompFlickable tracks two flags: the switch itself (public SwitchIsOn) and the player's wish
    /// (private wantSwitchOn, exposed only through its toggle gizmo). Setting only SwitchIsOn would
    /// leave the wish out of sync, so a colonist would walk over and flick it back. The controller
    /// therefore (1) uses the component's own public toggle gizmo to set the wish, (2) applies the
    /// switch immediately through the public SwitchIsOn setter, which raises the same on/off signals
    /// as a colonist flick, and (3) calls FlickUtility.UpdateFlickDesignation to drop any flick order.
    /// The result is then read back and verified.
    ///
    /// Members used (all public, verified present in the RimWorld 1.7.5028 assembly and used by the
    /// reference Power Grid Manager build for 1.6): CompFlickable.SwitchIsOn {get;set;},
    /// CompFlickable.CompGetGizmosExtra(), Command_Toggle.isActive / toggleAction,
    /// FlickUtility.UpdateFlickDesignation(Thing).
    /// </summary>
    public static class PowerDeviceController
    {
        private const int MaxLoggedTypes = 8;
        private static readonly HashSet<Type> LoggedTypes = new HashSet<Type>();

        public static SwitchOutcome SetSwitch(Building_PowerManagementConsole console, Building target, bool on)
        {
            ControlCheck check = PowerControlValidator.Validate(console, target);
            if (check != ControlCheck.Ok) return new SwitchOutcome { Result = SwitchResult.Refused, Check = check };

            CompFlickable flick = target.GetComp<CompFlickable>();
            Command_Toggle toggle;
            SwitchResult lookup = FindToggle(flick, out toggle);
            if (lookup != SwitchResult.Switched) return new SwitchOutcome { Result = lookup };

            try
            {
                bool changed = false;
                if (toggle.isActive() != on)
                {
                    toggle.toggleAction();
                    changed = true;
                }
                if (flick.SwitchIsOn != on)
                {
                    flick.SwitchIsOn = on;
                    changed = true;
                }
                FlickUtility.UpdateFlickDesignation(target);

                if (flick.SwitchIsOn != on || toggle.isActive() != on || flick.WantsFlick())
                    return new SwitchOutcome { Result = SwitchResult.VerificationFailed };
                return new SwitchOutcome { Result = changed ? SwitchResult.Switched : SwitchResult.AlreadyInState };
            }
            catch (Exception e)
            {
                Report(flick, e);
                return new SwitchOutcome { Result = SwitchResult.Failed };
            }
        }

        /// <summary>
        /// Finds exactly one usable toggle gizmo on the flick component. Modded components that offer
        /// none or several are refused rather than guessed at.
        /// </summary>
        private static SwitchResult FindToggle(CompFlickable flick, out Command_Toggle toggle)
        {
            toggle = null;
            try
            {
                IEnumerable<Gizmo> gizmos = flick.CompGetGizmosExtra();
                if (gizmos == null) return SwitchResult.NoUsableToggle;
                foreach (Gizmo gizmo in gizmos)
                {
                    var candidate = gizmo as Command_Toggle;
                    if (candidate == null || candidate.isActive == null || candidate.toggleAction == null) continue;
                    if (toggle != null) return SwitchResult.AmbiguousToggle;
                    toggle = candidate;
                }
            }
            catch (Exception e)
            {
                Report(flick, e);
                return SwitchResult.Failed;
            }
            return toggle == null ? SwitchResult.NoUsableToggle : SwitchResult.Switched;
        }

        /// <summary>Logs a failing component type once, capped, so a broken mod cannot flood Player.log.</summary>
        private static void Report(CompFlickable flick, Exception e)
        {
            Type type = flick?.GetType() ?? typeof(CompFlickable);
            if (LoggedTypes.Count >= MaxLoggedTypes || !LoggedTypes.Add(type)) return;
            Log.Warning("[Energetics Applied] Could not switch " + type.FullName + ": " + e.GetType().Name + ": " + e.Message +
                ". The building was left as it was.");
        }

        public static string LabelKey(SwitchResult result) => "EA_Switch_" + result;
    }
}
