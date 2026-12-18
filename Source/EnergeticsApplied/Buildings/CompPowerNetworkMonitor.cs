using System.Collections.Generic;
using RimWorld;
using Verse;

namespace EnergeticsApplied
{
    public class CompProperties_PowerNetworkMonitor : CompProperties
    {
        public CompProperties_PowerNetworkMonitor()
        {
            compClass = typeof(CompPowerNetworkMonitor);
        }
    }

    /// <summary>
    /// Per-console monitoring state: the cached snapshot of its network and its alert episodes.
    /// Scans are scheduled by <see cref="PowerConsoleMapComponent"/>; this comp never ticks itself.
    /// Only the set of active alert types is saved; snapshots and PowerNet references are rebuilt
    /// from the live game after loading.
    /// </summary>
    public class CompPowerNetworkMonitor : ThingComp
    {
        private readonly PowerNetworkScanner scanner = new PowerNetworkScanner();
        private readonly PowerAlertManager alerts = new PowerAlertManager();
        private PowerNetworkSnapshot snapshot = PowerNetworkSnapshot.Empty;
        private bool refreshRequested;

        private List<int> savedAlertTypes = new List<int>();
        private List<int> savedAlertTicks = new List<int>();

        public PowerNetworkSnapshot Snapshot => snapshot;
        public PowerAlertManager Alerts => alerts;
        public bool RefreshRequested => refreshRequested;
        public Building_PowerManagementConsole Console => parent as Building_PowerManagementConsole;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            parent.Map?.GetComponent<PowerConsoleMapComponent>()?.Register(this);
            refreshRequested = true;
        }

        /// <summary>Ask for a rescan on the next game tick (cheap; used after topology hints).</summary>
        public void RequestRefresh() => refreshRequested = true;

        /// <summary>Rescan right now. Used after switching so the UI reflects the change even while paused.</summary>
        public void RefreshNow()
        {
            if (Find.TickManager == null) return;
            Refresh(Find.TickManager.TicksGame, false);
        }

        /// <summary>Scans the network and, when <paramref name="evaluateAlerts"/>, advances alert state.</summary>
        public void Refresh(int tick, bool evaluateAlerts)
        {
            refreshRequested = false;
            Building_PowerManagementConsole console = Console;
            if (console == null) return;
            PowerNetworkSnapshot next = scanner.Scan(console, console.PowerTrader, tick);
            snapshot = next;
            if (!evaluateAlerts) return;

            List<AlertEvent> events = alerts.Evaluate(snapshot, EnergeticsAppliedMod.Settings.ToThresholds(), tick);
            if (events.Count == 0) return;
            PowerConsoleMapComponent mapComp = console.Map?.GetComponent<PowerConsoleMapComponent>();
            // Several consoles on one network would otherwise each announce the same problem.
            if (mapComp == null || mapComp.IsPrimaryFor(this)) PowerAlertNotifier.Notify(console, events);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) alerts.ExportActive(savedAlertTypes, savedAlertTicks);
            Scribe_Collections.Look(ref savedAlertTypes, "eaActiveAlertTypes", LookMode.Value);
            Scribe_Collections.Look(ref savedAlertTicks, "eaActiveAlertTicks", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (savedAlertTypes == null) savedAlertTypes = new List<int>();
                if (savedAlertTicks == null) savedAlertTicks = new List<int>();
                alerts.ImportActive(savedAlertTypes, savedAlertTicks);
            }
        }
    }
}
