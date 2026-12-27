# Changelog

## 0.1.0 (unreleased)
- Power Management Console (2x2, 100 W, steel + components, Electricity research, Power tab).
- Per-network monitoring: consumers, generators and batteries on the console's own PowerNet.
- Individual, multi-select and per-category on/off switching through vanilla CompFlickable, applied immediately.
- Battery monitoring with aggregate charge (total stored ÷ total capacity) and inferred charge trend.
- State-based alerts: power deficit, insufficient generation, low battery, critical battery, network disconnection; optional recovery messages; vanilla right-hand alerts.
- Vanilla-style **Power** inspect tab on the console (Overview with alerts, Devices, Rooms, Batteries); no separate window or gizmo.
- Power tab restyled: console name with status chips, thin meters, a one-line summary of where the network is heading.
- Fix: the Power tab no longer stays open over screens that other mods open as plain windows (e.g. WorkRoles). Setting to turn this off.
- Control-room furniture (Furniture tab, Electricity): control desk (3x1, 150 W), operator chair, server rack (80 W), breaker cabinet, distribution transformer (2x2) and grid schematic board (2x1, 50 W). Powered pieces glow faintly and have vanilla switches, so the console can control them.
- Circuit breaker (Power tab): conducts power; cuts or restores the switchable devices in its own enclosed room (restoring brings back exactly what it cut), cuts the biggest consumer, or switches any device from a list.
- Status beacon: wall-mounted, 1 W, no switch. Monitors its room and reports to consoles on the same network; glows green / amber / red; red when the grid is critical and the room is a major consumer or losing power. Selecting it offers the room breaker's controls. A "Room power critical" alert points to red beacons.
- Console rules: per-device readings inside a room need a beacon there; console switching needs a breaker there; outdoor devices are measured but only switched by hand. New Rooms tab; device list can group by room.
- "Control room" room type: rooms with a console or enough control-room furniture are named accordingly.
- RimWorld 1.7. No DLC, Harmony or other dependencies.
