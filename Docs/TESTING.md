# In-game test plan

Compiling is not proof that it works. Tick each item in **both** 1.6 and 1.7, and check `Player.log` for errors and warnings after each section. Dev mode helps: *god mode* for instant building, *Add/Remove power* debug actions, and `Damage → EMP` for battery stun.

| # | Scenario | Steps | Expected |
|---|---|---|---|
| 1 | Single network | Build console + generator + 3 benches + 1 battery, wire together. Open console. | All devices listed, totals match the vanilla power readout on a conduit. Console not in device list. |
| 2 | Two isolated networks | Second grid with its own console, no conduit between. | Each console lists only its own grid. Switching in one never affects the other. |
| 3 | New device | Wire in a new lamp while the dashboard is open. | Appears within ~1 s at 1x. |
| 4 | Device destroyed | Deconstruct a listed device (dashboard open, device selected for bulk). | Disappears; selection drops it; no errors. |
| 5 | Manual switch | Flick a device off via its own gizmo and let a colonist do it. | Console shows OFF after the flick. |
| 6 | Console switch is immediate | Click **Turn off** on a bench (game running and paused). | Switches **at once**; no flick designation icon; no colonist walks over; bench gizmo shows off. Turn on again likewise. |
| 7 | Bulk | Select 3 devices, **Selected OFF**, then **Category switch → Production: ON**. | Result line shows switched / already / skipped counts. |
| 8 | Non-flickable | Network with a device without a switch (any powered building without an on/off gizmo). | Listed as *Read-only*, cannot be selected, bulk skips it. |
| 9 | Battery charging | Generation > consumption. | Battery rows show *Charging (+N W)*; aggregate % rises. |
| 10 | Battery discharging | Turn generators off. | *Discharging*; aggregate is total stored ÷ total capacity. |
| 11 | Low battery | Drain below 30 %. | One *Low battery* message; vanilla warning alert on the right; no repeats. |
| 12 | Critical battery | Drain below 10 %. | One *Critical battery* message (red alert). |
| 13 | Power deficit | Empty batteries, generation below demand, devices on. | After the sustain time, one *Power deficit* message. |
| 14 | Recovery | Restore generation. | One *resolved* message per condition (if enabled in settings). |
| 15 | Console disconnection | Deconstruct the conduit to the console. | *Network disconnected* alert; dashboard shows *No connected network*; reconnect resolves it. |
| 16 | Console unpowered | Flick the console off. | Readings stay visible with an *unpowered* banner; all switch buttons disabled. |
| 17 | Console destruction | Destroy the console with the dashboard open. | Window closes; no errors. |
| 18 | Topology change | Split the grid by removing a conduit, then rejoin. | Lists update to the console's current side only. |
| 19 | Save / load | Save with an active low-battery alert, reload. | Alert still active, **no** repeat message; dashboard repopulates. |
| 20 | Map unload / reload | Console on a temporary map (caravan site), leave and return / or reload. | No errors; console works after returning. |
| 21 | Multiple consoles, one network | Two consoles on the same grid. | Each shows the same data; each alert announced once, not twice. |
| 22 | Rotation | Place console facing N/E/S/W. | Correct sprite for each direction. |
| 24 | Furniture placement | Build each control-room piece; rotate desk, chair and board through all four directions. | Correct sprites; chair is sittable and faces the desk; powered pieces glow only when powered. |
| 25 | Furniture on the console | Wire the desk, rack and board to a console's network. | They appear in the device list (Utility) and switch from the console like any device. |
| 26 | Control room | Enclose a console with a desk and chair; then a room with only racks + board (no console). | Room label reads "control room" in both; one server rack in a bedroom does not rename it. |
| 27 | Breaker scope | Breaker in a walled kitchen; a stove inside, a lamp just outside the door, both on one grid. | Breaker lists and cuts only the stove. Outdoors, it shows "not in an enclosed room" and its buttons are disabled. |
| 28 | Breaker cut / restore | Cut room power, manually switch one device back on, then Restore. | Cut is immediate; lever sprite drops; restore switches back exactly what was cut; survives save/load. |
| 29 | Cut biggest consumer | Room with a smelter and a lamp. | Smelter is cut first; button names it and its draw. |
| 30 | Beacon pairing and colours | Beacon in the breaker's room; drain the grid. | Pale with no breaker; green normally; amber on shortfall when the room is a major consumer; red on deficit; grey when unpowered; glow colour matches. |
| 31 | Room alert | Make one beacon red. | "Room power critical" alert appears and jumps to that beacon; clears when the room recovers. |
| 23 | Settings | Change thresholds, interval, grouping. | Take effect without restart; values persist. |

Offline (no game): `python3 Tests/static_checks.py` and `dotnet run --project Tests/EnergeticsApplied.Tests.csproj -c Release`.
