using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// One row per room on the console's network (plus the outdoors). Readings appear only for rooms
    /// with a powered status beacon; room actions only for rooms with a circuit breaker. Actions go
    /// through the room's breaker, so they obey exactly the same rules as using the breaker in person.
    /// </summary>
    public sealed class Panel_Rooms
    {
        private Vector2 scroll;
        private const float RowH = 40f;
        private const float BeaconW = 58f, BreakerW = 60f, DevW = 56f, DrawW = 80f, ShareW = 58f, BiggestW = 170f, StatusW = 104f, ActW = 270f;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap)
        {
            if (snap.Rooms.Count == 0)
            {
                ConsoleTheme.PanelBox(r);
                ConsoleTheme.Centered(r, "EA_State_NoDevices".Translate(), "EA_State_NoDevices_Desc".Translate());
                return;
            }
            var hint = new Rect(r.x, r.y, r.width, 22f);
            ConsoleTheme.Label(hint, "EA_Rooms_Hint".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            var table = new Rect(r.x, r.y + 26f, r.width, r.height - 26f);
            ConsoleTheme.PanelBox(table);

            var head = new Rect(table.x + 8f, table.y + 2f, table.width - 32f, 26f);
            float nameW = head.width - BeaconW - BreakerW - DevW - DrawW - ShareW - BiggestW - StatusW - ActW;
            float x = head.x;
            Header(ref x, head, nameW, "EA_Col_Room");
            Header(ref x, head, BeaconW, "EA_Col_Beacon");
            Header(ref x, head, BreakerW, "EA_Col_Breaker");
            Header(ref x, head, DevW, "EA_Col_Devices");
            Header(ref x, head, DrawW, "EA_Col_Draw");
            Header(ref x, head, ShareW, "EA_Col_Share");
            Header(ref x, head, BiggestW, "EA_Col_Biggest");
            Header(ref x, head, StatusW, "EA_Col_State");

            var inner = new Rect(table.x + 8f, table.y + 30f, table.width - 16f, table.height - 34f);
            var view = new Rect(0f, 0f, inner.width - 16f, snap.Rooms.Count * RowH);
            Widgets.BeginScrollView(inner, ref scroll, view);
            for (int i = 0; i < snap.Rooms.Count; i++)
                DrawRow(new Rect(0f, i * RowH, view.width, RowH), snap.Rooms[i], console, snap, nameW, i);
            Widgets.EndScrollView();
        }

        private static void Header(ref float x, Rect head, float w, string key)
        {
            ConsoleTheme.Label(new Rect(x, head.y, w - 6f, head.height), key.Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            x += w;
        }

        private static void DrawRow(Rect row, PowerRoomSummary room, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, float nameW, int index)
        {
            if (index % 2 == 1) ConsoleTheme.Fill(row, ConsoleTheme.RowAlt);
            if (Mouse.IsOver(row)) ConsoleTheme.Fill(row, ConsoleTheme.RowHover);
            Color stripe = StatusColor(room);
            ConsoleTheme.Fill(new Rect(row.x, row.y + 4f, 3f, row.height - 8f), stripe);

            float x = row.x + 10f;
            ConsoleTheme.Label(new Rect(x, row.y, nameW - 16f, row.height), room.Label, ConsoleTheme.TextColor);
            x = row.x + nameW;

            if (room.Outdoors)
            {
                ConsoleTheme.Label(new Rect(x, row.y, BeaconW + BreakerW, row.height), "EA_Rooms_OutdoorsNote".Translate(), ConsoleTheme.TextFaint, GameFont.Tiny);
            }
            else
            {
                Mark(new Rect(x, row.y, BeaconW, row.height), room.HasBeacon, "EA_Rooms_BeaconTip");
                Mark(new Rect(x + BeaconW, row.y, BreakerW, row.height), room.HasBreaker, "EA_Rooms_BreakerTip");
            }
            x += BeaconW + BreakerW;

            ConsoleTheme.Label(new Rect(x, row.y, DevW - 8f, row.height), room.DeviceCount.ToString(), ConsoleTheme.TextColor); x += DevW;
            string draw = room.Monitored ? PowerFormatting.Watts(room.Watts) : "—";
            string share = room.Monitored ? PowerFormatting.Percent(room.Share) : "—";
            ConsoleTheme.Label(new Rect(x, row.y, DrawW - 10f, row.height), draw, room.Monitored ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Small, TextAnchor.MiddleRight); x += DrawW;
            ConsoleTheme.Label(new Rect(x, row.y, ShareW - 10f, row.height), share, room.Monitored ? ConsoleTheme.TextDim : ConsoleTheme.TextFaint, GameFont.Tiny, TextAnchor.MiddleRight); x += ShareW;
            string biggest = !room.Monitored ? "EA_Rooms_NeedsBeacon".Translate().ToString()
                : room.Biggest != null ? room.Biggest.Label + "  " + PowerFormatting.Watts(room.Biggest.CurrentWatts) : "—";
            var bigRect = new Rect(x, row.y, BiggestW - 8f, row.height);
            ConsoleTheme.Label(bigRect, biggest, room.Monitored ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Tiny);
            if (room.Biggest?.Building != null && Widgets.ButtonInvisible(bigRect) && room.Biggest.Building.Spawned) CameraJumper.TryJumpAndSelect(room.Biggest.Building);
            x += BiggestW;

            string status = room.Outdoors ? "EA_Rooms_Manual".Translate().ToString()
                : !room.HasBeacon ? "EA_Rooms_Unmonitored".Translate().ToString()
                : ("EA_RoomStatusShort_" + room.Status).Translate().ToString();
            ConsoleTheme.Pill(new Rect(x, row.y + 9f, StatusW - 12f, row.height - 18f), status, stripe);
            x += StatusW;

            // Actions: only through a breaker in the room, and only while the console has power.
            var breaker = room.Breaker as Building_CircuitBreaker;
            bool can = !room.Outdoors && breaker != null && breaker.Spawned && snap.ControlsAvailable;
            float bw = (ActW - 16f) / 3f;
            var cut = new Rect(x, row.y + 6f, bw, row.height - 12f);
            var restore = new Rect(cut.xMax + 4f, cut.y, bw, cut.height);
            var shed = new Rect(restore.xMax + 4f, cut.y, bw, cut.height);
            if (ConsoleTheme.Button(cut, "EA_Rooms_Cut".Translate(), can && room.ControllableCount > 0, false, ConsoleTheme.Critical))
            { breaker.RefreshIfStale(); breaker.CutRoom(); console.Monitor.RefreshNow(); }
            if (ConsoleTheme.Button(restore, "EA_Rooms_Restore".Translate(), can && room.ControllableCount > 0, false, ConsoleTheme.Good))
            { breaker.RefreshIfStale(); breaker.RestoreRoom(); console.Monitor.RefreshNow(); }
            bool canShed = can && room.HasBeacon && room.Biggest != null && room.Biggest.Controllable && room.Biggest.Switch == DeviceSwitchState.On;
            if (ConsoleTheme.Button(shed, "EA_Rooms_CutBiggest".Translate(), canShed, false, ConsoleTheme.Warn))
            { breaker.SwitchDevice(room.Biggest.Building, false); console.Monitor.RefreshNow(); }
            if (!room.Outdoors && breaker == null) TooltipHandler.TipRegion(new Rect(x, row.y, ActW, row.height), "EA_Rooms_NoBreakerTip".Translate());
            else if (room.Outdoors) TooltipHandler.TipRegion(new Rect(x, row.y, ActW, row.height), "EA_Devices_OutdoorsTip".Translate());
            else if (!room.HasBeacon) TooltipHandler.TipRegion(shed, "EA_Rooms_NeedsBeaconTip".Translate());
        }

        private static void Mark(Rect r, bool yes, string tipKey)
        {
            ConsoleTheme.Label(r, yes ? "EA_Yes".Translate() : "EA_No".Translate(), yes ? ConsoleTheme.Good : ConsoleTheme.Critical, GameFont.Tiny);
            TooltipHandler.TipRegion(r, tipKey.Translate());
        }

        private static Color StatusColor(PowerRoomSummary room)
        {
            if (room.Outdoors || !room.HasBeacon) return ConsoleTheme.TextFaint;
            switch (room.Status)
            {
                case RoomPowerStatus.Critical: return ConsoleTheme.Critical;
                case RoomPowerStatus.Warning: return ConsoleTheme.Warn;
                case RoomPowerStatus.Normal: return ConsoleTheme.Good;
                default: return ConsoleTheme.TextDim;
            }
        }
    }
}
