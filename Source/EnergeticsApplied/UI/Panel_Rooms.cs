using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// One row per room on the console's network (plus the outdoors). Readings appear only for rooms
    /// with a powered status beacon; room actions only for rooms with a circuit breaker. Actions run
    /// through that room's breaker, so they obey the same rules as using the breaker in person.
    /// </summary>
    public sealed class Panel_Rooms
    {
        private Vector2 scroll;
        private const float RowH = 26f;
        private const float BeaconW = 48f, BreakerW = 52f, DrawW = 66f, ShareW = 44f, BiggestW = 136f, StatusW = 74f, ActW = 156f;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap)
        {
            if (snap.Rooms.Count == 0)
            {
                ConsoleTheme.Empty(r, "EA_State_NoDevices".Translate(), "EA_State_NoDevices_Desc".Translate());
                return;
            }
            ConsoleTheme.Label(new Rect(r.x + 2f, r.y, r.width, 34f), "EA_Rooms_Hint".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.UpperLeft);
            float y = r.y + 36f;
            var head = new Rect(r.x, y, r.width - 16f, 22f);
            float nameW = head.width - BeaconW - BreakerW - DrawW - ShareW - BiggestW - StatusW - ActW;
            float x = head.x + 6f;
            Header(ref x, head, nameW - 6f, "EA_Col_Room");
            Header(ref x, head, BeaconW, "EA_Col_Beacon");
            Header(ref x, head, BreakerW, "EA_Col_Breaker");
            Header(ref x, head, DrawW, "EA_Col_Draw");
            Header(ref x, head, ShareW, "EA_Col_Share");
            Header(ref x, head, BiggestW, "EA_Col_Biggest");
            Header(ref x, head, StatusW, "EA_Col_State");
            y += 24f;

            var inner = new Rect(r.x, y, r.width, r.yMax - y);
            var view = new Rect(0f, 0f, inner.width - 16f, snap.Rooms.Count * RowH);
            Widgets.BeginScrollView(inner, ref scroll, view);
            for (int i = 0; i < snap.Rooms.Count; i++)
                DrawRow(new Rect(0f, i * RowH, view.width, RowH), snap.Rooms[i], console, snap, nameW, i);
            Widgets.EndScrollView();
        }

        private static void Header(ref float x, Rect head, float w, string key)
        {
            ConsoleTheme.Label(new Rect(x, head.y, w - 4f, head.height), key.Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            x += w;
        }

        private static void DrawRow(Rect row, PowerRoomSummary room, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, float nameW, int index)
        {
            ConsoleTheme.Row(row, index);
            Color status = StatusColor(room);
            float x = row.x + 6f;
            ConsoleTheme.Label(new Rect(x, row.y, nameW - 10f, row.height), room.Label, ConsoleTheme.TextColor);
            x = row.x + nameW;

            if (room.Outdoors)
                ConsoleTheme.Label(new Rect(x, row.y, BeaconW + BreakerW, row.height), "EA_Rooms_OutdoorsNote".Translate(), ConsoleTheme.TextFaint, GameFont.Tiny);
            else
            {
                Mark(new Rect(x, row.y, BeaconW, row.height), room.HasBeacon, "EA_Rooms_BeaconTip");
                Mark(new Rect(x + BeaconW, row.y, BreakerW, row.height), room.HasBreaker, "EA_Rooms_BreakerTip");
            }
            x += BeaconW + BreakerW;

            ConsoleTheme.Label(new Rect(x, row.y, DrawW - 8f, row.height), room.Monitored ? PowerFormatting.Watts(room.Watts) : "—",
                room.Monitored ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Small, TextAnchor.MiddleRight); x += DrawW;
            ConsoleTheme.Label(new Rect(x, row.y, ShareW - 6f, row.height), room.Monitored ? PowerFormatting.Percent(room.Share) : "—",
                ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleRight); x += ShareW;
            var bigRect = new Rect(x + 4f, row.y, BiggestW - 8f, row.height);
            string biggest = !room.Monitored ? "EA_Rooms_NeedsBeacon".Translate().ToString()
                : room.Biggest != null ? room.Biggest.Label + " " + PowerFormatting.Watts(room.Biggest.CurrentWatts) : "—";
            ConsoleTheme.Label(bigRect, biggest, room.Monitored ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Tiny);
            if (room.Biggest?.Building != null && room.Biggest.Building.Spawned && Widgets.ButtonInvisible(bigRect)) CameraJumper.TryJumpAndSelect(room.Biggest.Building);
            x += BiggestW;

            string statusText = room.Outdoors ? "EA_Rooms_Manual".Translate().ToString()
                : !room.HasBeacon ? "EA_Rooms_Unmonitored".Translate().ToString()
                : ("EA_RoomStatusShort_" + room.Status).Translate().ToString();
            ConsoleTheme.Label(new Rect(x, row.y, StatusW - 4f, row.height), statusText, status, GameFont.Tiny);
            x += StatusW;

            var breaker = room.Breaker as Building_CircuitBreaker;
            bool can = !room.Outdoors && breaker != null && breaker.Spawned && snap.ControlsAvailable;
            float bw = (ActW - 8f) / 3f;
            var cut = new Rect(x, row.y + 2f, bw, row.height - 4f);
            var restore = new Rect(cut.xMax + 4f, cut.y, bw, cut.height);
            var shed = new Rect(restore.xMax + 4f, cut.y, bw, cut.height);
            if (ConsoleTheme.Button(cut, "EA_Rooms_Cut".Translate(), can && room.ControllableCount > 0))
            { breaker.RefreshIfStale(); breaker.CutRoom(); console.Monitor.RefreshNow(); }
            if (ConsoleTheme.Button(restore, "EA_Rooms_Restore".Translate(), can && room.ControllableCount > 0))
            { breaker.RefreshIfStale(); breaker.RestoreRoom(); console.Monitor.RefreshNow(); }
            bool canShed = can && room.HasBeacon && room.Biggest != null && room.Biggest.Controllable && room.Biggest.Switch == DeviceSwitchState.On;
            if (ConsoleTheme.Button(shed, "EA_Rooms_CutBiggest".Translate(), canShed))
            { breaker.SwitchDevice(room.Biggest.Building, false); console.Monitor.RefreshNow(); }
            TooltipHandler.TipRegion(cut, "EA_Rooms_CutTip".Translate());
            TooltipHandler.TipRegion(restore, "EA_Rooms_RestoreTip".Translate());
            TooltipHandler.TipRegion(shed, room.HasBeacon ? "EA_Rooms_CutBiggestTip".Translate() : "EA_Rooms_NeedsBeaconTip".Translate());
            if (room.Outdoors) TooltipHandler.TipRegion(new Rect(x, row.y, ActW, row.height), "EA_Devices_OutdoorsTip".Translate());
            else if (breaker == null) TooltipHandler.TipRegion(new Rect(x, row.y, ActW, row.height), "EA_Rooms_NoBreakerTip".Translate());
        }

        private static void Mark(Rect r, bool yes, string tipKey)
        {
            ConsoleTheme.Label(r, yes ? "EA_Yes".Translate() : "EA_No".Translate(), yes ? ConsoleTheme.Good : ConsoleTheme.TextFaint, GameFont.Tiny);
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
