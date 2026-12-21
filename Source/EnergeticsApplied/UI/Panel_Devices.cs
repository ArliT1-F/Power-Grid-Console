using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace EnergeticsApplied
{
    /// <summary>
    /// Device list with search, filters, sorting, grouping (category or room), multi-selection and bulk
    /// switching. All switching goes through PowerDeviceController / PowerBulkController.
    /// </summary>
    public sealed class Panel_Devices
    {
        private readonly DeviceListModel model = new DeviceListModel();
        private Vector2 scroll;
        private bool initialised;
        private string lastResult;
        private Color lastResultColor;

        private const float CheckW = 26f, DrawW = 74f, SwitchW = 52f, StateW = 92f, CtrlW = 86f;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap)
        {
            if (!initialised)
            {
                EnergeticsSettings s = EnergeticsAppliedMod.Settings;
                model.ShowNonControllable = s.ShowNonControllableDevices;
                model.GroupBy = s.DefaultGrouping;
                initialised = true;
            }
            if (snap.Devices.Count == 0)
            {
                ConsoleTheme.Empty(r, "EA_State_NoDevices".Translate(), "EA_State_NoDevices_Desc".Translate());
                return;
            }
            model.Update(snap);
            bool controls = snap.ControlsAvailable;

            float y = r.y;
            DrawToolbar(new Rect(r.x, y, r.width, 28f));
            y += 32f;
            DrawBulkBar(new Rect(r.x, y, r.width, 28f), console, snap, controls);
            y += 30f;
            string note = snap.Stats.ControllableCount == 0 ? "EA_State_NoControllable".Translate().ToString() : lastResult;
            if (!note.NullOrEmpty())
            {
                ConsoleTheme.Label(new Rect(r.x + 2f, y, r.width, 20f), note, snap.Stats.ControllableCount == 0 ? ConsoleTheme.Warn : lastResultColor, GameFont.Tiny);
                y += 20f;
            }

            DrawHeaderRow(new Rect(r.x, y, r.width - 16f, 22f));
            y += 24f;
            var inner = new Rect(r.x, y, r.width, r.yMax - y);
            if (model.Rows.Count == 0)
            {
                ConsoleTheme.Label(new Rect(inner.x + 4f, inner.y, inner.width, 26f), "EA_Devices_NoMatches".Translate(), ConsoleTheme.TextDim);
                return;
            }
            float rh = ConsoleTheme.RowHeight;
            var view = new Rect(0f, 0f, inner.width - 16f, model.Rows.Count * rh);
            Widgets.BeginScrollView(inner, ref scroll, view);
            int first = Mathf.Max(0, (int)(scroll.y / rh) - 1);
            int last = Mathf.Min(model.Rows.Count - 1, (int)((scroll.y + inner.height) / rh) + 1);
            for (int i = first; i <= last; i++)
            {
                var row = new Rect(0f, i * rh, view.width, rh);
                DeviceRow d = model.Rows[i];
                if (d.IsHeader) DrawGroupHeader(row, d);
                else DrawDeviceRow(row, d.Device, d.WattsText, console, controls, i);
            }
            Widgets.EndScrollView();
        }

        private void DrawToolbar(Rect r)
        {
            float x = r.x;
            string next = Widgets.TextField(new Rect(x, r.y + 1f, 150f, r.height - 2f), model.Search ?? "");
            if (next != model.Search) model.Search = next;
            if (model.Search.NullOrEmpty())
                ConsoleTheme.Label(new Rect(x + 6f, r.y, 140f, r.height), "EA_Devices_Search".Translate(), ConsoleTheme.TextFaint, GameFont.Tiny);
            x += 156f;

            string catLabel = model.CategoryFilter.HasValue
                ? DeviceClassifier.LabelKey(model.CategoryFilter.Value).Translate().ToString()
                : "EA_Devices_AllCategories".Translate().ToString();
            if (ConsoleTheme.Button(new Rect(x, r.y, 116f, r.height), catLabel))
            {
                var options = new List<FloatMenuOption> { new FloatMenuOption("EA_Devices_AllCategories".Translate(), () => model.CategoryFilter = null) };
                foreach (DeviceCategory c in model.PresentCategories)
                {
                    DeviceCategory captured = c;
                    options.Add(new FloatMenuOption(DeviceClassifier.LabelKey(c).Translate(), () => model.CategoryFilter = captured));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            x += 120f;
            string sortLabel = model.Sort == DeviceSort.Name ? "EA_Devices_SortName".Translate() : "EA_Devices_SortDraw".Translate();
            if (ConsoleTheme.Button(new Rect(x, r.y, 100f, r.height), sortLabel))
                model.Sort = model.Sort == DeviceSort.Name ? DeviceSort.ConsumptionDesc : DeviceSort.Name;
            x += 104f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 118f, r.height), "EA_Devices_GroupBy".Translate(("EA_Group_" + model.GroupBy).Translate().Named("MODE"))))
                model.GroupBy = (DeviceGrouping)(((int)model.GroupBy + 1) % 3);
            x += 126f;
            float cbW = (r.xMax - x) / 2f;
            Widgets.CheckboxLabeled(new Rect(x, r.y + 2f, cbW - 6f, 24f), "EA_Devices_ActiveOnly".Translate(), ref model.ActiveOnly);
            Widgets.CheckboxLabeled(new Rect(x + cbW, r.y + 2f, cbW, 24f), "EA_Devices_ControllableOnly".Translate(), ref model.ControllableOnly);
        }

        private void DrawBulkBar(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, bool controls)
        {
            float x = r.x;
            int selected = model.Selected.Count;
            ConsoleTheme.Label(new Rect(x + 2f, r.y, 90f, r.height), "EA_Devices_Selected".Translate(selected.Named("COUNT")),
                selected > 0 ? ConsoleTheme.TextColor : ConsoleTheme.TextDim, GameFont.Tiny);
            x += 92f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 92f, r.height), "EA_Devices_SelectVisible".Translate(), model.VisibleControllableCount() > 0))
                foreach (PowerDeviceRecord d in model.Visible) if (d.Controllable) model.Selected.Add(d.ThingId);
            x += 96f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 60f, r.height), "EA_Devices_ClearSelection".Translate(), selected > 0)) model.Selected.Clear();
            x += 72f;
            bool canBulk = controls && selected > 0;
            if (ConsoleTheme.Button(new Rect(x, r.y, 92f, r.height), "EA_Devices_SelectedOn".Translate(), canBulk)) RunBulk(console, SelectedBuildings(snap), true);
            x += 96f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 92f, r.height), "EA_Devices_SelectedOff".Translate(), canBulk)) RunBulk(console, SelectedBuildings(snap), false);
            x += 104f;
            bool canCategory = controls && snap.Stats.ControllableCount > 0;
            if (ConsoleTheme.Button(new Rect(x, r.y, r.xMax - x, r.height), "EA_Devices_CategoryActions".Translate(), canCategory))
            {
                var options = new List<FloatMenuOption>();
                foreach (DeviceCategory c in model.PresentCategories)
                {
                    DeviceCategory captured = c;
                    string name = DeviceClassifier.LabelKey(c).Translate();
                    options.Add(new FloatMenuOption("EA_Devices_CategoryOn".Translate(name.Named("CATEGORY")), () => RunBulk(console, CategoryBuildings(snap, captured), true)));
                    options.Add(new FloatMenuOption("EA_Devices_CategoryOff".Translate(name.Named("CATEGORY")), () => RunBulk(console, CategoryBuildings(snap, captured), false)));
                }
                if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        private static float NameWidth(float rowWidth) => rowWidth - CheckW - DrawW - SwitchW - StateW - CtrlW;

        private static void DrawHeaderRow(Rect r)
        {
            float x = r.x + CheckW, nameW = NameWidth(r.width);
            ConsoleTheme.Label(new Rect(x, r.y, nameW, r.height), "EA_Col_Device".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += nameW;
            ConsoleTheme.Label(new Rect(x, r.y, DrawW - 6f, r.height), "EA_Col_Draw".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleRight); x += DrawW;
            ConsoleTheme.Label(new Rect(x + 6f, r.y, SwitchW, r.height), "EA_Col_Switch".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += SwitchW;
            ConsoleTheme.Label(new Rect(x, r.y, StateW, r.height), "EA_Col_Electrical".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
        }

        private void DrawGroupHeader(Rect row, DeviceRow h)
        {
            Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.07f));
            string name = h.HeaderLabel ?? DeviceClassifier.LabelKey(h.Category).Translate().ToString();
            string total = h.HeaderMonitored ? PowerFormatting.Watts(h.HeaderWatts) : "EA_NoReading".Translate().ToString();
            ConsoleTheme.Label(new Rect(row.x + 6f, row.y, row.width - 130f, row.height), name + "  (" + h.HeaderCount + ")  ·  " + total, ConsoleTheme.TextColor, GameFont.Tiny);
            var sel = new Rect(row.xMax - 110f, row.y + 2f, 106f, row.height - 4f);
            if (Widgets.ButtonText(sel, "EA_Devices_SelectGroup".Translate(), false))
            {
                foreach (PowerDeviceRecord d in model.Visible)
                {
                    bool inGroup = h.HeaderLabel != null ? d.RoomId == h.RoomId : d.Category == h.Category;
                    if (inGroup && d.Controllable) model.Selected.Add(d.ThingId);
                }
            }
        }

        private void DrawDeviceRow(Rect row, PowerDeviceRecord d, string watts, Building_PowerManagementConsole console, bool controls, int index)
        {
            bool selected = model.Selected.Contains(d.ThingId);
            ConsoleTheme.Row(row, index, selected);
            float x = row.x;
            if (d.Controllable)
            {
                bool now = selected;
                Widgets.Checkbox(new Vector2(x + 2f, row.y + 1f), ref now, 24f);
                if (now != selected) { if (now) model.Selected.Add(d.ThingId); else model.Selected.Remove(d.ThingId); }
            }
            x += CheckW;

            float nameW = NameWidth(row.width);
            var nameRect = new Rect(x, row.y, nameW - 6f, row.height);
            ConsoleTheme.Label(nameRect, d.Label, ConsoleTheme.TextColor);
            if (model.GroupBy != DeviceGrouping.Room && !d.RoomLabel.NullOrEmpty())
            {
                Text.Font = GameFont.Small;
                float lw = Text.CalcSize(d.Label).x;
                ConsoleTheme.Label(new Rect(nameRect.x + lw + 8f, row.y, Mathf.Max(0f, nameRect.width - lw - 8f), row.height), d.RoomLabel, ConsoleTheme.TextFaint, GameFont.Tiny);
            }
            TooltipHandler.TipRegion(nameRect, DeviceClassifier.LabelKey(d.Category).Translate() + "\n" + "EA_Devices_JumpTip".Translate());
            if (Widgets.ButtonInvisible(nameRect) && d.Building != null && d.Building.Spawned) CameraJumper.TryJumpAndSelect(d.Building);
            x += nameW;

            var drawRect = new Rect(x, row.y, DrawW - 6f, row.height);
            ConsoleTheme.Label(drawRect, watts, d.Monitored && d.IsActive ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Small, TextAnchor.MiddleRight);
            if (!d.Monitored) TooltipHandler.TipRegion(drawRect, "EA_Devices_UnmonitoredTip".Translate());
            else if (d.ConfiguredWatts.HasValue)
                TooltipHandler.TipRegion(drawRect, "EA_Devices_ConfiguredTip".Translate(PowerFormatting.Watts(d.ConfiguredWatts.Value).Named("WATTS")));
            x += DrawW;

            DeviceSwitchState shownSwitch = d.Monitored || d.Controllable ? d.Switch : DeviceSwitchState.NoSwitch;
            string sw = shownSwitch == DeviceSwitchState.On ? "EA_Switch_On".Translate().ToString()
                : shownSwitch == DeviceSwitchState.Off ? "EA_Switch_Off".Translate().ToString() : "—";
            Color swc = shownSwitch == DeviceSwitchState.On ? ConsoleTheme.Good : shownSwitch == DeviceSwitchState.Off ? ConsoleTheme.Critical : ConsoleTheme.TextFaint;
            ConsoleTheme.Label(new Rect(x + 6f, row.y, SwitchW, row.height), sw, swc, GameFont.Tiny);
            x += SwitchW;

            string el; Color elc;
            if (!d.Monitored) { el = "EA_Electrical_NoBeacon".Translate(); elc = ConsoleTheme.TextFaint; }
            else if (d.Electrical == DeviceElectricalState.Powered) { el = "EA_Electrical_Powered".Translate(); elc = ConsoleTheme.TextDim; }
            else if (d.Electrical == DeviceElectricalState.BrokenDown) { el = "EA_Electrical_BrokenDown".Translate(); elc = ConsoleTheme.Critical; }
            else { el = "EA_Electrical_Unpowered".Translate(); elc = d.Switch == DeviceSwitchState.Off ? ConsoleTheme.TextFaint : ConsoleTheme.Warn; }
            ConsoleTheme.Label(new Rect(x, row.y, StateW, row.height), el, elc, GameFont.Tiny);
            x += StateW;

            var ctrl = new Rect(x + 2f, row.y + 1f, CtrlW - 4f, row.height - 2f);
            if (!d.Controllable)
            {
                string why, tip;
                if (!d.HasSwitch) { why = "EA_Devices_ReadOnly".Translate(); tip = "EA_Devices_ReadOnlyTip".Translate(); }
                else if (d.Placement == DevicePlacement.Outdoors) { why = "EA_Devices_Outdoors".Translate(); tip = "EA_Devices_OutdoorsTip".Translate(); }
                else { why = "EA_Devices_NoBreaker".Translate(); tip = "EA_Devices_NoBreakerTip".Translate(); }
                ConsoleTheme.Label(ctrl, why, ConsoleTheme.TextFaint, GameFont.Tiny, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(ctrl, tip);
                return;
            }
            bool on = d.Switch == DeviceSwitchState.On;
            if (ConsoleTheme.Button(ctrl, on ? "EA_Devices_TurnOff".Translate() : "EA_Devices_TurnOn".Translate(), controls))
            {
                SwitchOutcome outcome = PowerDeviceController.SetSwitch(console, d.Building, !on);
                console.Monitor.RefreshNow();
                model.Invalidate();
                if (outcome.Succeeded)
                {
                    lastResult = null;
                    SoundDefOf.FlickSwitch.PlayOneShotOnCamera();
                }
                else
                {
                    lastResult = BulkSummary.DescribeFailure(d.Label, outcome);
                    lastResultColor = ConsoleTheme.Warn;
                    SoundDefOf.ClickReject.PlayOneShotOnCamera();
                }
            }
        }

        private void RunBulk(Building_PowerManagementConsole console, List<Building> targets, bool on)
        {
            BulkOperationResult result = PowerBulkController.Apply(console, targets, on);
            console.Monitor.RefreshNow();
            model.Invalidate();
            lastResult = BulkSummary.Describe(result);
            lastResultColor = result.Skipped + result.Failed > 0 ? ConsoleTheme.Warn : ConsoleTheme.Good;
            if (result.Switched > 0) SoundDefOf.FlickSwitch.PlayOneShotOnCamera();
        }

        private List<Building> SelectedBuildings(PowerNetworkSnapshot snap)
        {
            var list = new List<Building>();
            foreach (PowerDeviceRecord d in snap.Devices) if (model.Selected.Contains(d.ThingId)) list.Add(d.Building);
            return list;
        }

        private static List<Building> CategoryBuildings(PowerNetworkSnapshot snap, DeviceCategory category)
        {
            var list = new List<Building>();
            foreach (PowerDeviceRecord d in snap.Devices) if (d.Category == category && d.Controllable) list.Add(d.Building);
            return list;
        }
    }
}
