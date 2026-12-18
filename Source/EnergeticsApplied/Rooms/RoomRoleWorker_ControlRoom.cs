using System.Collections.Generic;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Marks a building as control-room equipment and says how strongly it defines the room.</summary>
    public class ControlRoomFurniture : DefModExtension
    {
        public float roomScore = 10f;
    }

    /// <summary>
    /// Names a room "control room" when it holds enough control-room equipment. A power management
    /// console alone (score 40) outweighs a small workshop; without a console the room needs at least
    /// <see cref="MinScoreWithoutConsole"/> worth of furniture, so one server rack in a bedroom or
    /// workshop does not rename it. Bedrooms, hospitals and prisons keep their roles (their workers
    /// score far higher), exactly as with vanilla's laboratory and workshop roles.
    /// </summary>
    public class RoomRoleWorker_ControlRoom : RoomRoleWorker
    {
        public const float MinScoreWithoutConsole = 30f;

        public override float GetScore(Room room)
        {
            float score = 0f;
            bool hasConsole = false;
            List<Thing> things = room.ContainedAndAdjacentThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing t = things[i];
                ControlRoomFurniture ext = t.def.GetModExtension<ControlRoomFurniture>();
                if (ext == null || t.Position.GetRoom(t.Map) != room) continue;
                score += ext.roomScore;
                if (t is Building_PowerManagementConsole) hasConsole = true;
            }
            if (!hasConsole && score < MinScoreWithoutConsole) return 0f;
            return score;
        }
    }
}
