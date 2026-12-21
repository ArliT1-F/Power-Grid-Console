# Design notes

## Network discovery
The console's `CompPowerTrader.PowerNet` is read fresh on every scan; it is never stored or saved. The scanner walks only that net's `powerComps` (traders) and `batteryComps`, which vanilla keeps current, so cost scales with the size of one network, not the map. Vanilla rebuilds `PowerNet` objects when wiring changes; the scanner notices a new instance (`NetworkId`) and flags `TopologyChanged`.

Generators are traders that are `CompPowerPlant` or declare a negative consumption. Everything else on the trader list is a device. The console itself is excluded from the device list but its own draw is counted in the totals, so the balance matches vanilla.

## States that are kept separate
- **Switch** (`DeviceSwitchState`): the vanilla flick switch, On / Off / no switch.
- **Electrical** (`DeviceElectricalState`): whether the device actually receives power, Powered / Unpowered / Broken down.
- **Console** (`ConsoleStatus`): Online / Unpowered (wired in, no power) / Disconnected (not wired in).

Measured draw (`PowerOutput` while `PowerOn`) is shown in the table; the configured rating is a tooltip and is never used as if it were measured.

## Switching
`PowerDeviceController.SetSwitch` is the only writer. It re-validates against live state (console online, target exists, player-owned, has `CompFlickable`, and one of its power comps is on the console's current net), then:
1. invokes the flick component's own toggle gizmo to set vanilla's *desired* state,
2. sets `CompFlickable.SwitchIsOn` so the change happens immediately (same signals as a colonist flick),
3. calls `FlickUtility.UpdateFlickDesignation` to remove any pending flick order,
4. reads the state back and reports `VerificationFailed` if it did not stick.

Modded switches with zero or several toggle gizmos are refused, not guessed. Bulk operations call the same method per target and report switched / already / skipped (with reasons) / failed.

## Alerts
`PowerAlertManager` is a per-console state machine with no game references (covered by offline tests). Deficits and generation shortfalls must persist for a configurable time (default 600 ticks) before they start and clear after half that (min 120 ticks), so a flapping condition never produces messages. Battery thresholds start immediately and clear with a 2 % hysteresis band. Low and critical battery use the aggregate (total stored ÷ total capacity).

- *Power deficit* (critical): something switched on is unpowered, generation is below demand, and storage is under 1 Wd.
- *Insufficient generation* (warning): consumption exceeds generation (batteries draining).
- *Network disconnection* (warning): the console has no PowerNet. Other conditions end quietly, since nothing can be measured.

Alerts keep being evaluated while the console is wired in but unpowered: a deficit that starves the console is exactly the case that must be reported. Only the controls are disabled.

When several consoles share a network, the one with the lowest thing id announces messages; every console still tracks and displays its own alerts. Only the set of active alert types and their start ticks is saved, so loading a game neither loses nor repeats notifications.

## Rooms: beacons monitor, breakers control
A device's **placement** is its enclosed room (`Room.ProperRoom`, not a doorway; a roof is optional, so a walled compound counts) or *outdoors*.

| Placement | Console readings (draw, powered state) | Console switching |
|---|---|---|
| Outdoors | yes | never: switch by hand or with a vanilla power switch |
| Room with a powered status beacon on the console's network | yes | only if the room also has a breaker on that network |
| Room without such a beacon | hidden ("no beacon"); network totals still exact | only if the room has a breaker on that network |

Network totals (generation, consumption, storage) always come from the network itself. `IPowerControlSource.CheckScope` enforces the switching rule at action time (`Outdoors`, `NoBreaker`); a breaker's own scope is its room (`NotInRoom`). Room actions from the console run through that room's breaker, so they follow the breaker's rules exactly.

The **status beacon** is a wall attachment (vanilla wall-lamp pattern: `Placeworker_AttachedToWall`, `BuildingOnTop`), draws 1 W and has no switch: it monitors whenever it is connected and powered, and goes dark (the room becomes unmonitored) when it is not. The **circuit breaker** is a power transmitter like vanilla's power switch. "Cut biggest consumer" and per-device draw at the breaker also need a beacon, since the beacon does the measuring; "cut room" and "restore" do not. Devices the breaker cut are saved as references so restore brings back exactly those.

Every `2 × MonitoringIntervalTicks` the map component builds one report per (room, network) that has a beacon or breaker (each PowerNet scanned once per tick), marks the biggest-consuming monitored room per network and evaluates `RoomPowerEvaluator`:
- network severity: critical on power deficit or critical battery, warning on generation shortfall or low battery;
- the room counts when it is the biggest monitored consumer on that net or uses at least 25 % of consumption;
- **critical** if the network is critical and the room counts or has starved devices; **warning** if the network is struggling and the room counts; otherwise **normal**. Unmonitored rooms have no status.

Beacons swap texture and `CompGlower` colour only when their status changes (`DirtyMapMesh`). Nothing here switches anything on its own.

## Performance
- One scan per console every `MonitoringIntervalTicks` (default 60, range 30–600), staggered by thing id.
- While the dashboard is open it refreshes the snapshot every 30 ticks; no scans happen while paused except straight after a switch.
- The device list model rebuilds only when the snapshot version or a filter changes; rows draw only for the visible scroll range.
- Despawned or destroyed consoles are dropped by the map component; the inspect tab simply disappears when its console is deselected or destroyed.

## Compatibility
Built and verified against RimWorld **1.7.5028** assemblies (zero warnings). The 1.6 binary uses the same source and APIs, all of which predate 1.6, but has not yet been compiled against 1.6 assemblies; see TESTING.md.
