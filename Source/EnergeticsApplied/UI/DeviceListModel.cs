using System;
using System.Collections.Generic;

namespace EnergeticsApplied
{
    public enum DeviceSort
    {
        Name = 0,
        ConsumptionDesc = 1
    }

    /// <summary>A visible row: either a category header or a device with pre-formatted strings.</summary>
    public sealed class DeviceRow
    {
        public bool IsHeader;
        public DeviceCategory Category;
        public int HeaderCount;
        public float HeaderWatts;
        public PowerDeviceRecord Device;
        public string WattsText;
    }

    /// <summary>
    /// Filters, sorts and groups snapshot devices. Rebuilds only when the snapshot version or a
    /// filter changes, so drawing a frame does no sorting and almost no allocation. Pure logic.
    /// </summary>
    public sealed class DeviceListModel
    {
        public string Search = "";
        public DeviceCategory? CategoryFilter;
        public DeviceSort Sort = DeviceSort.Name;
        public bool ActiveOnly;
        public bool ControllableOnly;
        public bool ShowNonControllable = true;
        public bool Grouped = true;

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
                   (ActiveOnly ? 1 : 0) + (ControllableOnly ? 1 : 0) + (ShowNonControllable ? 1 : 0) + (Grouped ? 1 : 0);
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
                if (ActiveOnly && !d.IsActive) continue;
                if ((ControllableOnly || !ShowNonControllable) && !d.Controllable) continue;
                if (needle != null && (d.Label == null || d.Label.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                scratch.Add(d);
            }
            PresentCategories.Sort();
            // Selection never refers to devices that are no longer on this network.
            Selected.RemoveWhere(id => !present.Contains(id));

            scratch.Sort(Compare);
            if (!Grouped)
            {
                for (int i = 0; i < scratch.Count; i++) AddDevice(scratch[i]);
                return;
            }
            // Stable grouping: category order, then the chosen sort inside each group.
            scratch.Sort((a, b) =>
            {
                int c = a.Category.CompareTo(b.Category);
                return c != 0 ? c : Compare(a, b);
            });
            DeviceRow header = null;
            for (int i = 0; i < scratch.Count; i++)
            {
                PowerDeviceRecord d = scratch[i];
                if (header == null || header.Category != d.Category)
                {
                    header = new DeviceRow { IsHeader = true, Category = d.Category };
                    Rows.Add(header);
                }
                header.HeaderCount++;
                header.HeaderWatts += d.CurrentWatts;
                AddDevice(d);
            }
        }

        private void AddDevice(PowerDeviceRecord d)
        {
            Visible.Add(d);
            Rows.Add(new DeviceRow { Device = d, Category = d.Category, WattsText = PowerFormatting.Watts(d.CurrentWatts) });
        }

        private int Compare(PowerDeviceRecord a, PowerDeviceRecord b)
        {
            int c;
            if (Sort == DeviceSort.ConsumptionDesc)
            {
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
