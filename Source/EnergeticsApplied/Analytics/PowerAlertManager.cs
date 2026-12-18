using System.Collections.Generic;

namespace EnergeticsApplied
{
    /// <summary>
    /// State-based alert evaluation for one console. It consumes the console's cached snapshot
    /// statistics and never touches the map. Each condition is a small state machine:
    ///   inactive --(condition true for SustainTicks)--> active   (emits Started once)
    ///   active   --(condition false for the clear time)--> inactive (emits Resolved once)
    /// Battery thresholds use a small hysteresis band so a battery hovering at 30% does not flap.
    /// No game references: the class is covered by the offline tests.
    /// </summary>
    public sealed class PowerAlertManager
    {
        public const int HistoryCap = 40;
        /// <summary>Battery alerts clear only once charge is this far above the threshold.</summary>
        public const float BatteryHysteresis = 0.02f;
        /// <summary>Lowest clear delay for sustained conditions, so a single good sample cannot end an episode.</summary>
        public const int MinClearTicks = 120;

        private sealed class Condition
        {
            public PowerAlert Active;
            public int TrueSince = -1;
            public int FalseSince = -1;
        }

        private readonly Condition[] conditions = new Condition[5];
        private readonly List<PowerAlert> history = new List<PowerAlert>(HistoryCap);
        private readonly List<AlertEvent> events = new List<AlertEvent>(4);

        public PowerAlertManager()
        {
            for (int i = 0; i < conditions.Length; i++) conditions[i] = new Condition();
        }

        /// <summary>Newest first. Includes both active and resolved episodes.</summary>
        public IReadOnlyList<PowerAlert> History => history;

        public bool IsActive(PowerAlertType type) => conditions[(int)type].Active != null;

        public AlertSeverity? HighestActiveSeverity
        {
            get
            {
                AlertSeverity? best = null;
                for (int i = 0; i < conditions.Length; i++)
                {
                    PowerAlert a = conditions[i].Active;
                    if (a != null && (!best.HasValue || a.Severity > best.Value)) best = a.Severity;
                }
                return best;
            }
        }

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < conditions.Length; i++) if (conditions[i].Active != null) n++;
                return n;
            }
        }

        public void CollectActive(List<PowerAlert> into)
        {
            for (int i = 0; i < conditions.Length; i++) if (conditions[i].Active != null) into.Add(conditions[i].Active);
        }

        /// <summary>
        /// Evaluates every condition against a snapshot and returns the transitions that happened.
        /// The returned list is reused; copy it if you need to keep it.
        /// </summary>
        public List<AlertEvent> Evaluate(PowerNetworkSnapshot snapshot, AlertThresholds t, int tick)
        {
            events.Clear();
            if (!t.AlertsEnabled)
            {
                for (int i = 0; i < conditions.Length; i++) EndQuietly((PowerAlertType)i, tick);
                return events;
            }

            bool connected = snapshot != null && snapshot.IsConnected;
            Step(PowerAlertType.NetworkDisconnected, !connected, tick, 0, 0, connected ? null : "");
            if (!connected)
            {
                // No network means no data: other conditions are unknown, not resolved. End them
                // without a recovery message so reconnecting does not look like a fix.
                EndQuietly(PowerAlertType.PowerDeficit, tick);
                EndQuietly(PowerAlertType.InsufficientGeneration, tick);
                EndQuietly(PowerAlertType.LowBattery, tick);
                EndQuietly(PowerAlertType.CriticalBattery, tick);
                return events;
            }

            PowerNetworkStatistics s = snapshot.Stats;
            int sustain = t.SustainTicks < 0 ? 0 : t.SustainTicks;
            int clear = sustain / 2 < MinClearTicks ? MinClearTicks : sustain / 2;
            int netId = snapshot.NetworkId;

            if (t.DeficitWarningsEnabled)
            {
                bool deficit = IsPowerDeficit(s);
                Step(PowerAlertType.PowerDeficit, deficit, tick, sustain, clear, deficit ? DeficitDetail(s) : null, netId);
                bool shortfall = IsInsufficientGeneration(s);
                Step(PowerAlertType.InsufficientGeneration, shortfall, tick, sustain, clear, shortfall ? ShortfallDetail(s) : null, netId);
            }
            else
            {
                EndQuietly(PowerAlertType.PowerDeficit, tick);
                EndQuietly(PowerAlertType.InsufficientGeneration, tick);
            }

            float? fraction = s.StorageFraction;
            if (fraction.HasValue)
            {
                float f = fraction.Value;
                StepThreshold(PowerAlertType.CriticalBattery, f, t.CriticalBatteryFraction, tick, netId);
                StepThreshold(PowerAlertType.LowBattery, f, t.LowBatteryFraction, tick, netId);
            }
            else
            {
                // Batteries were removed: there is nothing to warn about any more.
                EndQuietly(PowerAlertType.CriticalBattery, tick);
                EndQuietly(PowerAlertType.LowBattery, tick);
            }
            return events;
        }

        /// <summary>
        /// Consumers that want power are being starved: something wants power, generation cannot
        /// cover demand, and the batteries are (effectively) empty.
        /// </summary>
        public static bool IsPowerDeficit(PowerNetworkStatistics s)
        {
            return s.UnpoweredWantingCount > 0 && s.GenerationWatts + 0.5f < s.DemandWatts && s.StoredWattDays < 1f;
        }

        /// <summary>Generators produce less than consumers draw, so any batteries are draining.</summary>
        public static bool IsInsufficientGeneration(PowerNetworkStatistics s)
        {
            return s.ConsumptionWatts > 0.5f && s.GenerationWatts + 0.5f < s.ConsumptionWatts;
        }

        private static string DeficitDetail(PowerNetworkStatistics s)
        {
            return s.UnpoweredWantingCount + "|" + PowerFormatting.Watts(s.DemandWatts - s.GenerationWatts);
        }

        private static string ShortfallDetail(PowerNetworkStatistics s)
        {
            return PowerFormatting.Watts(s.ConsumptionWatts - s.GenerationWatts);
        }

        private void StepThreshold(PowerAlertType type, float fraction, float threshold, int tick, int netId)
        {
            Condition c = conditions[(int)type];
            bool below = c.Active != null ? fraction < threshold + BatteryHysteresis : fraction < threshold;
            // Battery levels change slowly and are already smoothed, so they start immediately.
            Step(type, below, tick, 0, 0, below ? PowerFormatting.Percent(fraction) : null, netId);
        }

        private void Step(PowerAlertType type, bool condition, int tick, int sustainTicks, int clearTicks, string detail, int netId = 0)
        {
            Condition c = conditions[(int)type];
            if (condition)
            {
                c.FalseSince = -1;
                if (c.TrueSince < 0) c.TrueSince = tick;
                if (c.Active != null)
                {
                    c.Active.Detail = detail;
                    if (netId != 0) c.Active.NetworkId = netId;
                    return;
                }
                if (tick - c.TrueSince < sustainTicks) return;
                var alert = new PowerAlert
                {
                    Type = type,
                    Severity = PowerAlert.SeverityOf(type),
                    StartTick = tick,
                    Detail = detail,
                    NetworkId = netId
                };
                c.Active = alert;
                AddHistory(alert);
                events.Add(new AlertEvent { Kind = AlertEventKind.Started, Alert = alert });
            }
            else
            {
                c.TrueSince = -1;
                if (c.Active == null) return;
                if (c.FalseSince < 0) c.FalseSince = tick;
                if (tick - c.FalseSince < clearTicks) return;
                c.Active.EndTick = tick;
                events.Add(new AlertEvent { Kind = AlertEventKind.Resolved, Alert = c.Active });
                c.Active = null;
                c.FalseSince = -1;
            }
        }

        private void EndQuietly(PowerAlertType type, int tick)
        {
            Condition c = conditions[(int)type];
            c.TrueSince = -1;
            c.FalseSince = -1;
            if (c.Active == null) return;
            c.Active.EndTick = tick;
            c.Active.EndedQuietly = true;
            c.Active = null;
        }

        private void AddHistory(PowerAlert alert)
        {
            history.Insert(0, alert);
            if (history.Count > HistoryCap) history.RemoveAt(history.Count - 1);
        }

        // ---- Persistence (plain values only; no snapshots or game objects) ----

        /// <summary>Active condition types and their start ticks, for saving.</summary>
        public void ExportActive(List<int> types, List<int> startTicks)
        {
            types.Clear();
            startTicks.Clear();
            for (int i = 0; i < conditions.Length; i++)
            {
                if (conditions[i].Active == null) continue;
                types.Add(i);
                startTicks.Add(conditions[i].Active.StartTick);
            }
        }

        /// <summary>
        /// Restores conditions that were active when the game was saved, without notifying again.
        /// Their details are refreshed at the first evaluation after loading.
        /// </summary>
        public void ImportActive(List<int> types, List<int> startTicks)
        {
            if (types == null || startTicks == null) return;
            int n = types.Count < startTicks.Count ? types.Count : startTicks.Count;
            for (int i = 0; i < n; i++)
            {
                int index = types[i];
                if (index < 0 || index >= conditions.Length || conditions[index].Active != null) continue;
                var alert = new PowerAlert
                {
                    Type = (PowerAlertType)index,
                    Severity = PowerAlert.SeverityOf((PowerAlertType)index),
                    StartTick = startTicks[i]
                };
                conditions[index].Active = alert;
                conditions[index].TrueSince = startTicks[i];
                AddHistory(alert);
            }
        }
    }
}
