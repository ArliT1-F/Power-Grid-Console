using System;
using System.Collections.Generic;

namespace EnergeticsApplied
{
    public enum DeviceSort
    {
        Name = 0,
        ConsumptionDesc = 1
    }

    /// <summary>A visible row: either a group header (category or room) or a device with pre-formatted strings.</summary>
    public sealed class DeviceRow
    {
        public bool IsHeader;
        public DeviceCategory Category;
        public int RoomId;
        public string HeaderLabel;
        public int HeaderCount;
        public float HeaderWatts;
        /// <summary>False when any device in the group has hidden readings; the header then shows no total.</summary>
        public bool HeaderMonitored = true;
        public PowerDeviceRecord Device;
        public string WattsText;
    }

    /// <summary>
    /// Filters, sorts and groups snapshot devices. Rebuilds only when the snapshot version or a
    /// filter changes, so drawing a frame does no sorting and almost no allocation. Pure logic.
    /// Devices whose readings are hidden (room without a beacon) sort after measured ones by draw.
    /// </summary>
    public sealed class DeviceListModel
    {
        public string Search = "";
        public DeviceCategory? CategoryFilter;
        public DeviceSort Sort = DeviceSort.Name;
        public bool ActiveOnly;
        public bool ControllableOnly;
        public bool ShowNonControllable = true;
        public DeviceGrouping GroupBy = DeviceGrouping.Category;

        public readonly HashSet<int> Selected = new HashSet<int>();
        public readonly List<DeviceRow> Rows = new List<DeviceRow>();
        /// <summary>Devices currently visible (after filters), in display order.</summary>
        public readonly List<PowerDeviceRecord> Visible = new List<PowerDeviceRecord>();
        /// <summary>Categories present on the network, for the filter menu.</summary>
        public readonly List<DeviceCategory> PresentCategories = new List<DeviceCategory>();

        private int builtVersion = -1;
        private string builtKey;
        private readonly List<PowerDeviceRecord> scratch = new List<PowerDeviceRecord>();
        private readonly HashSet<int> present = new HashSet<int>();

        public void Invalidate() => builtVersion = -1;

        public void Update(PowerNetworkSnapshot snap)
        {
            string key = Key();
            if (snap.Version == builtVersion && key == builtKey) return;
            builtVersion = snap.Version;
            builtKey = key;
            Build(snap.Devices);
        }

        private string Key()
        {
            return Search + "|" + (CategoryFilter.HasValue ? ((int)CategoryFilter.Value).ToString() : "-") + "|" + (int)Sort + "|" +
                   (ActiveOnly ? 1 : 0) + (ControllableOnly ? 1 : 0) + (ShowNonControllable ? 1 : 0) + (int)GroupBy;
        }

        public void Build(List<PowerDeviceRecord> devices)
        {
            Rows.Clear();
            Visible.Clear();
            scratch.Clear();
            present.Clear();
            PresentCategories.Clear();

            string needle = string.IsNullOrEmpty(Search) ? null : Search.Trim();
            for (int i = 0; i < devices.Count; i++)
            {
                PowerDeviceRecord d = devices[i];
                present.Add(d.ThingId);
                if (!PresentCategories.Contains(d.Category)) PresentCategories.Add(d.Category);
                if (CategoryFilter.HasValue && d.Category != CategoryFilter.Value) continue;
                // "Active" needs a reading: unmonitored devices cannot be shown as active.
                if (ActiveOnly && !(d.Monitored && d.IsActive)) continue;
                if ((ControllableOnly || !ShowNonControllable) && !d.Controllable) continue;
                if (needle != null && !Matches(d, needle)) continue;
                scratch.Add(d);
            }
            PresentCategories.Sort();
            // Selection never refers to devices that are no longer on this network or switchable.
            Selected.RemoveWhere(id => !present.Contains(id));

            if (GroupBy == DeviceGrouping.None)
            {
                scratch.Sort(Compare);
                for (int i = 0; i < scratch.Count; i++) AddDevice(scratch[i]);
                return;
            }
            bool byRoom = GroupBy == DeviceGrouping.Room;
            scratch.Sort((a, b) =>
            {
                int c = byRoom ? CompareRooms(a, b) : a.Category.CompareTo(b.Category);
                return c != 0 ? c : Compare(a, b);
            });
            DeviceRow header = null;
            for (int i = 0; i < scratch.Count; i++)
            {
                PowerDeviceRecord d = scratch[i];
                bool newGroup = header == null || (byRoom ? header.RoomId != d.RoomId : header.Category != d.Category);
                if (newGroup)
                {
                    header = new DeviceRow { IsHeader = true, Category = d.Category, RoomId = d.RoomId, HeaderLabel = byRoom ? d.RoomLabel : null };
                    Rows.Add(header);
                }
                header.HeaderCount++;
                if (d.Monitored) header.HeaderWatts += d.CurrentWatts; else header.HeaderMonitored = false;
                AddDevice(d);
            }
        }

        private static bool Matches(PowerDeviceRecord d, string needle)
        {
            return (d.Label != null && d.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                || (d.RoomLabel != null && d.RoomLabel.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Rooms alphabetically, outdoors last.</summary>
        private static int CompareRooms(PowerDeviceRecord a, PowerDeviceRecord b)
        {
            bool ao = a.Placement == DevicePlacement.Outdoors, bo = b.Placement == DevicePlacement.Outdoors;
            if (ao != bo) return ao ? 1 : -1;
            int c = string.Compare(a.RoomLabel, b.RoomLabel, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : a.RoomId.CompareTo(b.RoomId);
        }

        private void AddDevice(PowerDeviceRecord d)
        {
            Visible.Add(d);
            Rows.Add(new DeviceRow { Device = d, Category = d.Category, RoomId = d.RoomId, WattsText = d.Monitored ? PowerFormatting.Watts(d.CurrentWatts) : "—" });
        }

        private int Compare(PowerDeviceRecord a, PowerDeviceRecord b)
        {
            int c;
            if (Sort == DeviceSort.ConsumptionDesc)
            {
                if (a.Monitored != b.Monitored) return a.Monitored ? -1 : 1;
                c = b.CurrentWatts.CompareTo(a.CurrentWatts);
                if (c != 0) return c;
            }
            c = string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : a.ThingId.CompareTo(b.ThingId);
        }

        public int VisibleControllableCount()
        {
            int n = 0;
            for (int i = 0; i < Visible.Count; i++) if (Visible[i].Controllable) n++;
            return n;
        }
    }
}
