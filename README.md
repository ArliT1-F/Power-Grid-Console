# Energetics Applied

A RimWorld mod that adds the **Power Management Console**: a buildable terminal that monitors and controls the electrical network it is wired into.

Console → its PowerNet → the devices on that network → monitoring and control.

- **Per-network.** Each console sees only the network it is connected to. Two isolated grids need two consoles.
- **Monitoring.** Live consumption per device, generator output and status, battery charge and trend, and totals for generation, consumption, net balance and storage.
- **Control.** Switch devices on or off one at a time, by selection, or by category. Switching uses the vanilla on/off switch and takes effect **immediately**: no colonist has to walk over and flick it. Devices without a switch are listed read-only.
- **Alerts.** State-based: one message when a condition starts and (optionally) one when it resolves, never one per update. Power deficit, insufficient generation, low battery (30%), critical battery (10%) and network disconnection.
- **Vanilla electricity only.** No power simulation of its own, no automatic switching, never writes `CompPowerTrader.PowerOn`.
- RimWorld **1.6 and 1.7**. No DLC, Harmony or other mods.

## Building

| Game | Command | Output |
|---|---|---|
| 1.7 (Waylith, needs .NET 10 SDK) | `RIMWORLD_DIR=/path/to/RimWorld ./build.sh` | `1.7/Assemblies/EnergeticsApplied.dll` |
| 1.6 (Unity/Mono) | `RIMWORLD_MANAGED_DIR=/path/to/RimWorld/RimWorldLinux_Data/Managed ./build.sh` | `1.6/Assemblies/EnergeticsApplied.dll` |

`LoadFolders.xml` routes each game version to its own assembly folder, so the two binaries never mix.

Offline checks (no game needed):

```sh
python3 Tests/static_checks.py
dotnet run --project Tests/EnergeticsApplied.Tests.csproj -c Release
```

To try it in game, link the repository into the game's `Mods` folder, e.g. `ln -s "$PWD" "<RimWorld>/Mods/EnergeticsApplied"`.

## Layout

```
Source/EnergeticsApplied/
  Core/        Mod entry, settings, map component (scan cadence, console registry)
  Buildings/   Building_PowerManagementConsole, CompPowerNetworkMonitor
  Power/       PowerNetworkScanner, snapshot and record types, device classifier
  Control/     PowerControlValidator, PowerDeviceController, PowerBulkController
  Analytics/   PowerAlertManager (state machine), notifier, vanilla Alert classes
  UI/          Window_PowerManagement, four panels, theme, device list model
  Utilities/   Formatting and pure math
```

Responsibilities are separated: the scanner never switches anything, the controller never draws UI, the alert manager reads cached snapshots and never scans, and the UI reads snapshots instead of querying the electrical system.

See [`Docs/TESTING.md`](Docs/TESTING.md) for the in-game test plan and [`Docs/DESIGN.md`](Docs/DESIGN.md) for technical decisions.
