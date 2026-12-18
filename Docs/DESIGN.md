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

## Rooms: breakers and beacons
`IPowerControlSource` lets the console and the circuit breaker share one validated switching path. A breaker's scope is its own *enclosed* room (`ProperRoom`, not outdoors) **and** its own network; the validator adds `NotInRoom` to the usual checks. The breaker is a power transmitter (like vanilla's power switch), so it needs no power of its own. Devices it cuts are saved as references so "restore" brings back exactly those.

Every `2 × MonitoringIntervalTicks` the map component scans each breaker's network once (shared across breakers on the same net), builds a room report (devices whose position is in the room, room draw, share of network, starved devices), marks the biggest-consuming room per network, and evaluates `RoomPowerEvaluator`:
- network severity: critical on power deficit or critical battery, warning on generation shortfall or low battery;
- the room counts when it is the biggest consumer among breaker rooms on that net or uses ≥ 25 % of consumption;
- **critical** if the network is critical and the room counts or has starved devices; **warning** if the network is struggling and the room counts; otherwise **normal**.

A status beacon pairs with the breaker in its room, swaps its texture and changes its `CompGlower` colour only when the status changes (`DirtyMapMesh`), and forwards the breaker's commands. Nothing here switches anything on its own.

## Performance
- One scan per console every `MonitoringIntervalTicks` (default 60, range 30–600), staggered by thing id.
- While the dashboard is open it refreshes the snapshot every 30 ticks; no scans happen while paused except straight after a switch.
- The device list model rebuilds only when the snapshot version or a filter changes; rows draw only for the visible scroll range.
- Despawned or destroyed consoles are dropped by the map component; the window closes itself when its console is gone or the map changes.

## Compatibility
Built and verified against RimWorld **1.7.5028** assemblies (zero warnings). The 1.6 binary uses the same source and APIs, all of which predate 1.6, but has not yet been compiled against 1.6 assemblies; see TESTING.md.
