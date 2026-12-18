using System;
using System.Collections.Generic;
using EnergeticsApplied;

internal static class Program
{
    private static int passed, failed;

    private static void Check(bool ok, string name)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static AlertThresholds T(int sustain = 600) => new AlertThresholds
    {
        AlertsEnabled = true, LowBatteryFraction = 0.30f, CriticalBatteryFraction = 0.10f,
        DeficitWarningsEnabled = true, SustainTicks = sustain
    };

    private static PowerNetworkSnapshot Net(float gen, float cons, float stored, float cap, int starved = 0, float unmet = 0f, int id = 7)
    {
        var s = new PowerNetworkSnapshot { Status = ConsoleStatus.Online, NetworkId = id };
        s.Stats.GenerationWatts = gen; s.Stats.ConsumptionWatts = cons;
        s.Stats.StoredWattDays = stored; s.Stats.CapacityWattDays = cap;
        s.Stats.UnpoweredWantingCount = starved; s.Stats.UnmetDemandWatts = unmet;
        if (cap > 0) s.Stats.BatteryCount = 1;
        return s;
    }

    private static int Count(List<AlertEvent> ev, AlertEventKind k, PowerAlertType t)
    {
        int n = 0;
        foreach (var e in ev) if (e.Kind == k && e.Alert.Type == t) n++;
        return n;
    }

    private static void Main()
    {
        Aggregate();
        Trend();
        BatteryAlerts();
        DeficitAlerts();
        Disconnection();
        Persistence();
        DisabledAlerts();
        ListModel();
        RoomStatus();
        Console.WriteLine($"Passed {passed}, failed {failed}");
        Environment.Exit(failed == 0 ? 0 : 1);
    }

    private static void Aggregate()
    {
        // 1 small full battery + 2 large empty ones: ratio of sums, not mean of percentages.
        float stored = 100f + 0f + 0f, cap = 100f + 1000f + 1000f;
        Check(Math.Abs(PowerNetworkStatistics.AggregateFraction(stored, cap).Value - 100f / 2100f) < 1e-6, "aggregate is ratio of sums");
        Check(PowerNetworkStatistics.AggregateFraction(5f, 0f) == null, "no capacity -> null");
        Check(PowerNetworkStatistics.AggregateFraction(50f, 40f) == 1f, "clamped at 100%");
        var s = new PowerNetworkStatistics { GenerationWatts = 500, ConsumptionWatts = 800, UnmetDemandWatts = 200 };
        Check(s.NetWatts == -300f && s.DemandWatts == 1000f, "net and demand");
    }

    private static void Trend()
    {
        // +1 Wd over 60 ticks = 1000 W.
        Check(Math.Abs(PowerMath.TrendWatts(10f, 11f, 60) - 1000f) < 0.01f, "trend watts");
        Check(PowerMath.ClassifyTrend(1000f) == BatteryTrend.Charging, "charging");
        Check(PowerMath.ClassifyTrend(-1000f) == BatteryTrend.Discharging, "discharging");
        // Vanilla self-discharge (5 W) must read as steady.
        Check(PowerMath.ClassifyTrend(PowerMath.TrendWatts(100f, 100f - 5f * 60 / 60000f, 60)) == BatteryTrend.Steady, "self-discharge is steady");
        Check(PowerMath.TrendWatts(1f, 2f, 0) == 0f, "zero interval safe");
    }

    private static void BatteryAlerts()
    {
        var m = new PowerAlertManager();
        var ev = m.Evaluate(Net(1000, 500, 500, 1000), T(), 0);
        Check(ev.Count == 0, "50%: no alerts");
        ev = m.Evaluate(Net(1000, 500, 250, 1000), T(), 60);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.LowBattery) == 1, "25%: low starts");
        ev = m.Evaluate(Net(1000, 500, 240, 1000), T(), 120);
        Check(ev.Count == 0, "still low: no repeat notification");
        ev = m.Evaluate(Net(1000, 500, 305, 1000), T(), 180);
        Check(ev.Count == 0 && m.IsActive(PowerAlertType.LowBattery), "30.5%: within hysteresis, stays active");
        ev = m.Evaluate(Net(1000, 500, 50, 1000), T(), 240);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.CriticalBattery) == 1, "5%: critical starts");
        Check(m.HighestActiveSeverity == AlertSeverity.Critical, "highest severity critical");
        ev = m.Evaluate(Net(1000, 500, 330, 1000), T(), 300);
        Check(Count(ev, AlertEventKind.Resolved, PowerAlertType.CriticalBattery) == 1 &&
              Count(ev, AlertEventKind.Resolved, PowerAlertType.LowBattery) == 1, "33%: both resolve once");
        Check(m.ActiveCount == 0, "nothing active");
        ev = m.Evaluate(Net(1000, 500, 0, 0), T(), 360);
        Check(ev.Count == 0, "no batteries: no battery alerts");
    }

    private static void DeficitAlerts()
    {
        var m = new PowerAlertManager();
        // Starved devices, no storage, generation below demand.
        var deficit = Net(200, 200, 0, 0, starved: 3, unmet: 600);
        Check(PowerAlertManager.IsPowerDeficit(deficit.Stats), "deficit detected");
        var ev = m.Evaluate(deficit, T(600), 0);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.PowerDeficit) == 0, "deficit not before sustain");
        ev = m.Evaluate(deficit, T(600), 300);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.PowerDeficit) == 0, "deficit not at half sustain");
        ev = m.Evaluate(deficit, T(600), 600);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.PowerDeficit) == 1, "deficit after sustain");
        ev = m.Evaluate(deficit, T(600), 660);
        Check(ev.Count == 0, "no repeat while sustained");
        var ok = Net(1000, 200, 0, 0);
        ev = m.Evaluate(ok, T(600), 720);
        Check(ev.Count == 0 && m.IsActive(PowerAlertType.PowerDeficit), "one good sample does not resolve");
        ev = m.Evaluate(ok, T(600), 1080);
        Check(Count(ev, AlertEventKind.Resolved, PowerAlertType.PowerDeficit) == 1, "resolves after clear time");

        // Batteries covering a shortfall: insufficient generation but no deficit.
        var m2 = new PowerAlertManager();
        var draining = Net(300, 800, 400, 1000);
        Check(!PowerAlertManager.IsPowerDeficit(draining.Stats) && PowerAlertManager.IsInsufficientGeneration(draining.Stats), "draining is shortfall not deficit");
        m2.Evaluate(draining, T(0), 0);
        Check(m2.IsActive(PowerAlertType.InsufficientGeneration) && !m2.IsActive(PowerAlertType.PowerDeficit), "shortfall active immediately with sustain 0");

        // Flapping condition never reaches the sustain time.
        var m3 = new PowerAlertManager();
        for (int t = 0; t < 3000; t += 60)
        {
            var e = m3.Evaluate((t / 60) % 2 == 0 ? deficit : ok, T(600), t);
            Check(e.Count == 0, "flapping deficit is never reported");
        }
    }

    private static void Disconnection()
    {
        var m = new PowerAlertManager();
        m.Evaluate(Net(0, 0, 50, 1000), T(), 0);
        Check(m.IsActive(PowerAlertType.CriticalBattery), "critical before disconnect");
        var off = new PowerNetworkSnapshot { Status = ConsoleStatus.Disconnected };
        var ev = m.Evaluate(off, T(), 60);
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.NetworkDisconnected) == 1, "disconnect starts");
        Check(Count(ev, AlertEventKind.Resolved, PowerAlertType.CriticalBattery) == 0 && !m.IsActive(PowerAlertType.CriticalBattery),
            "battery alert ends quietly on disconnect");
        ev = m.Evaluate(Net(1000, 0, 900, 1000), T(), 120);
        Check(Count(ev, AlertEventKind.Resolved, PowerAlertType.NetworkDisconnected) == 1, "reconnect resolves at once");
        Check(Count(ev, AlertEventKind.Started, PowerAlertType.LowBattery) == 0, "healthy network after reconnect: no new alerts");
        ev = m.Evaluate(Net(1000, 0, 900, 1000), T(), 180);
        Check(ev.Count == 0, "no repeat resolution");
    }

    private static void Persistence()
    {
        var m = new PowerAlertManager();
        m.Evaluate(Net(0, 0, 50, 1000), T(), 100);
        var types = new List<int>(); var ticks = new List<int>();
        m.ExportActive(types, ticks);
        Check(types.Count == 2 && ticks[0] == 100, "export low + critical");
        var loaded = new PowerAlertManager();
        loaded.ImportActive(types, ticks);
        var ev = loaded.Evaluate(Net(0, 0, 50, 1000), T(), 200);
        Check(ev.Count == 0 && loaded.ActiveCount == 2, "after load: no duplicate notifications");
        loaded.ImportActive(new List<int> { 99, -1 }, new List<int> { 0, 0 });
        Check(loaded.ActiveCount == 2, "bad saved data ignored");
    }

    private static void DisabledAlerts()
    {
        var m = new PowerAlertManager();
        m.Evaluate(Net(0, 0, 50, 1000), T(), 0);
        var t = T(); t.AlertsEnabled = false;
        var ev = m.Evaluate(Net(0, 0, 50, 1000), t, 60);
        Check(ev.Count == 0 && m.ActiveCount == 0, "disabling alerts clears silently");
        var t2 = T(0); t2.DeficitWarningsEnabled = false;
        m.Evaluate(Net(0, 500, 0, 0, starved: 2, unmet: 500), t2, 120);
        Check(!m.IsActive(PowerAlertType.PowerDeficit) && !m.IsActive(PowerAlertType.InsufficientGeneration), "deficit warnings can be disabled");
        for (int i = 0; i < 100; i++) m.Evaluate(i % 2 == 0 ? Net(0, 0, 50, 1000) : Net(0, 0, 900, 1000), T(), 1000 + i * 1000);
        Check(m.History.Count <= PowerAlertManager.HistoryCap, "history is bounded");
    }

    private static void RoomStatus()
    {
        const float low = 0.30f, crit = 0.10f;
        var healthy = Net(2000, 1000, 800, 1000).Stats;
        Check(RoomPowerEvaluator.Evaluate(healthy, 900, 0, true, low, crit) == RoomPowerStatus.Normal, "healthy grid: big room is normal");

        var draining = Net(500, 1000, 600, 1000).Stats;   // shortfall, batteries fine
        Check(RoomPowerEvaluator.Evaluate(draining, 400, 0, false, low, crit) == RoomPowerStatus.Warning, "shortfall: 40% room is warning");
        Check(RoomPowerEvaluator.Evaluate(draining, 100, 0, false, low, crit) == RoomPowerStatus.Normal, "shortfall: 10% room stays normal");
        Check(RoomPowerEvaluator.Evaluate(draining, 100, 0, true, low, crit) == RoomPowerStatus.Warning, "shortfall: top room is warning even if small");

        var deficit = Net(200, 200, 0, 0, starved: 4, unmet: 900).Stats;
        Check(RoomPowerEvaluator.Evaluate(deficit, 150, 0, false, low, crit) == RoomPowerStatus.Critical, "deficit: 75% room is critical");
        Check(RoomPowerEvaluator.Evaluate(deficit, 20, 2, false, low, crit) == RoomPowerStatus.Critical, "deficit: starved room is critical");
        Check(RoomPowerEvaluator.Evaluate(deficit, 20, 0, false, low, crit) == RoomPowerStatus.Normal, "deficit: small unaffected room normal");

        var lowBattery = Net(1000, 900, 50, 1000).Stats;   // 5% stored, generation covering load
        Check(RoomPowerEvaluator.NetworkSeverity(lowBattery, low, crit) == AlertSeverity.Critical, "critical battery is critical severity");
        Check(RoomPowerEvaluator.Evaluate(lowBattery, 0, 0, true, low, crit) == RoomPowerStatus.Normal, "top room drawing nothing is not flagged");
        Check(Math.Abs(RoomPowerEvaluator.Share(250, healthy) - 0.25f) < 1e-6, "share");
        Check(RoomPowerEvaluator.Share(100, Net(0, 0, 0, 0).Stats) == 0f, "share with no consumption");
    }

    private static PowerDeviceRecord D(int id, string label, DeviceCategory cat, float watts, bool ctrl)
    {
        return new PowerDeviceRecord
        {
            ThingId = id, Label = label, Category = cat, CurrentWatts = watts, Controllable = ctrl,
            Electrical = watts > 0 ? DeviceElectricalState.Powered : DeviceElectricalState.Unpowered,
            Switch = ctrl ? (watts > 0 ? DeviceSwitchState.On : DeviceSwitchState.Off) : DeviceSwitchState.NoSwitch
        };
    }

    private static void ListModel()
    {
        var snap = new PowerNetworkSnapshot { Version = 1 };
        snap.Devices.Add(D(1, "Electric smelter", DeviceCategory.Production, 700, true));
        snap.Devices.Add(D(2, "Standing lamp", DeviceCategory.Lighting, 75, true));
        snap.Devices.Add(D(3, "Electric stove", DeviceCategory.Food, 0, true));
        snap.Devices.Add(D(4, "Mystery machine", DeviceCategory.Other, 50, false));
        snap.Devices.Add(D(5, "Fabrication bench", DeviceCategory.Production, 250, true));

        var m = new DeviceListModel { GroupBy = DeviceGrouping.None };
        m.Update(snap);
        Check(m.Visible.Count == 5 && m.Visible[0].Label == "Electric smelter", "alphabetical sort");
        m.Sort = DeviceSort.ConsumptionDesc; m.Update(snap);
        Check(m.Visible[0].ThingId == 1 && m.Visible[4].ThingId == 3, "consumption sort");
        m.Search = "BENCH"; m.Update(snap);
        Check(m.Visible.Count == 1 && m.Visible[0].ThingId == 5, "case-insensitive search");
        m.Search = ""; m.ActiveOnly = true; m.Update(snap);
        Check(m.Visible.Count == 4, "active filter");
        m.ActiveOnly = false; m.ControllableOnly = true; m.Update(snap);
        Check(m.Visible.Count == 4 && !m.Visible.Exists(d => d.ThingId == 4), "controllable filter");
        m.ControllableOnly = false; m.CategoryFilter = DeviceCategory.Production; m.Update(snap);
        Check(m.Visible.Count == 2, "category filter");
        m.CategoryFilter = null; m.GroupBy = DeviceGrouping.Category; m.Sort = DeviceSort.Name; m.Update(snap);
        int headers = 0; foreach (var r in m.Rows) if (r.IsHeader) headers++;
        Check(headers == 4 && m.Rows[0].IsHeader && m.Rows[0].Category == DeviceCategory.Production && m.Rows[0].HeaderCount == 2, "grouping");
        Check(Math.Abs(m.Rows[0].HeaderWatts - 950f) < 0.01f, "group watts");

        m.Selected.Add(1); m.Selected.Add(2);
        var snap2 = new PowerNetworkSnapshot { Version = 2 };
        snap2.Devices.Add(snap.Devices[0]);
        m.Update(snap2);
        Check(m.Selected.Count == 1 && m.Selected.Contains(1), "selection pruned when device leaves network");
        int before = m.Rows.Count; m.Update(snap2);
        Check(m.Rows.Count == before, "no rebuild without change");

        // Rooms: an unmonitored room hides readings, sorts last by draw, and its header shows no total.
        var rs = new PowerNetworkSnapshot { Version = 5 };
        PowerDeviceRecord Rm(int id, string label, float w, int room, string roomLabel, bool monitored, bool outdoors = false)
        {
            var d = D(id, label, DeviceCategory.Production, w, true);
            d.RoomId = room; d.RoomLabel = roomLabel; d.Monitored = monitored;
            d.Placement = outdoors ? DevicePlacement.Outdoors : DevicePlacement.Room;
            return d;
        }
        rs.Devices.Add(Rm(11, "Smelter", 700, 3, "Workshop", false));
        rs.Devices.Add(Rm(12, "Stove", 350, 4, "Kitchen", true));
        rs.Devices.Add(Rm(13, "Lamp", 75, 4, "Kitchen", true));
        rs.Devices.Add(Rm(14, "Sun lamp", 2900, 0, "Outdoors", true, outdoors: true));
        var rm = new DeviceListModel { GroupBy = DeviceGrouping.None, Sort = DeviceSort.ConsumptionDesc };
        rm.Update(rs);
        Check(rm.Visible[rm.Visible.Count - 1].ThingId == 11, "unmonitored device sorts last by draw despite 700 W");
        Check(rm.Rows.Find(r => r.Device != null && r.Device.ThingId == 11).WattsText == "—", "unmonitored draw hidden");
        rm.ActiveOnly = true; rm.Update(rs);
        Check(!rm.Visible.Exists(d => d.ThingId == 11), "active filter excludes unmonitored");
        rm.ActiveOnly = false; rm.GroupBy = DeviceGrouping.Room; rm.Sort = DeviceSort.Name; rm.Update(rs);
        Check(rm.Rows[0].IsHeader && rm.Rows[0].HeaderLabel == "Kitchen" && Math.Abs(rm.Rows[0].HeaderWatts - 425f) < 0.01f, "room grouping with total");
        var ws = rm.Rows.Find(r => r.IsHeader && r.HeaderLabel == "Workshop");
        Check(ws != null && !ws.HeaderMonitored, "unmonitored room header has no total");
        Check(rm.Rows[rm.Rows.Count - 2].IsHeader && rm.Rows[rm.Rows.Count - 2].HeaderLabel == "Outdoors", "outdoors grouped last");
        rm.Search = "kitch"; rm.Update(rs);
        Check(rm.Visible.Count == 2, "search matches room label");
    }
}
