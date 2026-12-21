# In-game test plan

Compiling is not proof that it works. Tick each item in **both** 1.6 and 1.7, and check `Player.log` for errors and warnings after each section. Dev mode helps: *god mode* for instant building, *Add/Remove power* debug actions, and `Damage → EMP` for battery stun.

| # | Scenario | Steps | Expected |
|---|---|---|---|
| 1 | Single network | Build console + generator + 3 benches + 1 battery, wire together. Select the console and open its **Power** tab. | All devices listed, totals match the vanilla power readout on a conduit. Console not in device list. |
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
| 17 | Console destruction | Destroy the console with its Power tab open. | Tab closes with the selection; no errors. |
| 18 | Topology change | Split the grid by removing a conduit, then rejoin. | Lists update to the console's current side only. |
| 19 | Save / load | Save with an active low-battery alert, reload. | Alert still active, **no** repeat message; dashboard repopulates. |
| 20 | Map unload / reload | Console on a temporary map (caravan site), leave and return / or reload. | No errors; console works after returning. |
| 21 | Multiple consoles, one network | Two consoles on the same grid. | Each shows the same data; each alert announced once, not twice. |
| 22 | Rotation | Place console facing N/E/S/W. | Correct sprite for each direction. |
| 24 | Furniture placement | Build each control-room piece; rotate desk, chair and board through all four directions. | Correct sprites; chair is sittable and faces the desk; powered pieces glow only when powered. |
| 25 | Furniture on the console | Wire the desk, rack and board to a console's network. | They appear in the device list (Utility) and switch from the console like any device. |
| 26 | Control room | Enclose a console with a desk and chair; then a room with only racks + board (no console). | Room label reads "control room" in both; one server rack in a bedroom does not rename it. |
| 27 | Breaker scope | Breaker in a walled kitchen; a stove inside, a lamp just outside the door, both on one grid. | Breaker lists and cuts only the stove. Outdoors it shows "not in an enclosed room" and its buttons are disabled. |
| 28 | Breaker cut / restore | Cut room power, manually switch one device back on, then Restore. | Cut is immediate; lever sprite drops; restore switches back exactly what was cut; survives save/load. |
| 29 | Beacon mounting | Place the beacon against walls in all four directions. | Only placeable on walls; lens faces into the room; no on/off gizmo; draws 1 W. |
| 30 | Beacon monitoring | Room with a beacon vs a room without, both on the console's grid. | Console shows draw only for the beacon room; the other shows "No beacon" / "—", network totals unchanged. Disconnect the beacon: the room becomes unmonitored. |
| 31 | Console switching needs a breaker | Switch a bench in a room without a breaker, then add one. | Refused ("no circuit breaker in its room") until the breaker exists; then works from the Devices and Rooms tabs. |
| 32 | Outdoor devices | Outdoor sun lamp and turret on the console grid; then wall the area in and add a breaker. | Draw visible, never switchable while outdoors; switchable once enclosed with a breaker. |
| 33 | Rooms tab | Several rooms with mixed beacons/breakers; drain the grid. | Status, share and biggest consumer only with a beacon; Cut room / Restore / Cut biggest only with a breaker (Cut biggest also needs a beacon). |
| 34 | Beacon colours and alert | Drain the grid. | Green normally; amber on shortfall for a major-consumer room; red on deficit; "Room power critical" alert jumps to red beacons. |
| 23 | Settings | Change thresholds, interval, grouping. | Take effect without restart; values persist. |

Offline (no game): `python3 Tests/static_checks.py` and `dotnet run --project Tests/EnergeticsApplied.Tests.csproj -c Release`.

## Mod compatibility

| # | Mods | Check | Expected |
|---|------|-------|----------|
| 35 | Vanilla Furniture Expanded – Power | Wire a nuclear reactor, chemfuel/gas generators and VFE batteries to a console. | All generators listed under generation (including the nuclear reactor); VFE batteries counted in storage. |
| 36 | Rimatomics | Wire turbines, a transformer and a pulsed power capacitor. | Running turbines count as generation; capacitors listed as "(capacitor)" and kept out of the battery reserve and its alerts. |
| 37 | Rimefeller | Wire fuel power plants. | Listed as generators; switchable from the console when inside a breaker room. |
| 38 | Progression: Power | Start a new colony. | Circuit breaker and status beacon need Electricity **and** Power switch research; without the mod, Electricity only. |
