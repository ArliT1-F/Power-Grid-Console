using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace EnergeticsApplied
{
    /// <summary>
    /// Device table with search, filters, sorting, grouping, multi-selection and bulk switching.
    /// All switching goes through PowerDeviceController / PowerBulkController; nothing here touches
    /// game state directly.
    /// </summary>
    public sealed class Panel_Devices
    {
        private readonly DeviceListModel model = new DeviceListModel();
        private Vector2 scroll;
        private bool initialised;
        private string lastResult;
        private Color lastResultColor;

        // Column layout (relative to row width)
        private const float CheckW = 28f, CatW = 110f, DrawW = 90f, SwitchW = 80f, ElecW = 110f, CtrlW = 96f;

        public void Draw(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap)
        {
            if (!initialised)
            {
                EnergeticsSettings s = EnergeticsAppliedMod.Settings;
                model.ShowNonControllable = s.ShowNonControllableDevices;
                model.Grouped = s.DefaultGrouping == DeviceGrouping.Category;
                initialised = true;
            }
            if (snap.Devices.Count == 0)
            {
                ConsoleTheme.PanelBox(r);
                ConsoleTheme.Centered(r, "EA_State_NoDevices".Translate(), "EA_State_NoDevices_Desc".Translate());
                return;
            }
            model.Update(snap);
            bool controls = snap.ControlsAvailable;

            float y = r.y;
            DrawToolbar(new Rect(r.x, y, r.width, 30f));
            y += 38f;
            DrawBulkBar(new Rect(r.x, y, r.width, 30f), console, snap, controls);
            y += 36f;
            if (snap.Stats.ControllableCount == 0)
            {
                ConsoleTheme.Label(new Rect(r.x, y, r.width, 22f), "EA_State_NoControllable".Translate(), ConsoleTheme.Warn, GameFont.Tiny);
                y += 24f;
            }
            else if (!lastResult.NullOrEmpty())
            {
                ConsoleTheme.Label(new Rect(r.x, y, r.width, 22f), lastResult, lastResultColor, GameFont.Tiny);
                y += 24f;
            }

            var table = new Rect(r.x, y, r.width, r.yMax - y);
            ConsoleTheme.PanelBox(table);
            DrawHeaderRow(new Rect(table.x + 8f, table.y + 2f, table.width - 32f, 26f));
            var inner = new Rect(table.x + 8f, table.y + 30f, table.width - 16f, table.height - 34f);
            if (model.Rows.Count == 0)
            {
                ConsoleTheme.Label(inner.TopPartPixels(30f), "EA_Devices_NoMatches".Translate(), ConsoleTheme.TextDim);
                return;
            }
            var view = new Rect(0f, 0f, inner.width - 16f, model.Rows.Count * ConsoleTheme.RowHeight);
            Widgets.BeginScrollView(inner, ref scroll, view);
            int first = Mathf.Max(0, (int)(scroll.y / ConsoleTheme.RowHeight) - 1);
            int last = Mathf.Min(model.Rows.Count - 1, (int)((scroll.y + inner.height) / ConsoleTheme.RowHeight) + 1);
            for (int i = first; i <= last; i++)
            {
                var row = new Rect(0f, i * ConsoleTheme.RowHeight, view.width, ConsoleTheme.RowHeight);
                DeviceRow d = model.Rows[i];
                if (d.IsHeader) DrawGroupHeader(row, d, console, controls);
                else DrawDeviceRow(row, d.Device, d.WattsText, console, controls, i);
            }
            Widgets.EndScrollView();
        }

        private void DrawToolbar(Rect r)
        {
            float x = r.x;
            ConsoleTheme.Label(new Rect(x, r.y, 52f, r.height), "EA_Devices_Search".Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            x += 52f;
            string next = Widgets.TextField(new Rect(x, r.y + 2f, 200f, r.height - 4f), model.Search ?? "");
            if (next != model.Search) model.Search = next;
            x += 208f;

            string catLabel = model.CategoryFilter.HasValue
                ? DeviceClassifier.LabelKey(model.CategoryFilter.Value).Translate().ToString()
                : "EA_Devices_AllCategories".Translate().ToString();
            if (ConsoleTheme.Button(new Rect(x, r.y, 150f, r.height), catLabel + " ▾", true, model.CategoryFilter.HasValue))
            {
                var options = new List<FloatMenuOption> { new FloatMenuOption("EA_Devices_AllCategories".Translate(), () => model.CategoryFilter = null) };
                foreach (DeviceCategory c in model.PresentCategories)
                {
                    DeviceCategory captured = c;
                    options.Add(new FloatMenuOption(DeviceClassifier.LabelKey(c).Translate(), () => model.CategoryFilter = captured));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
            x += 158f;

            string sortLabel = model.Sort == DeviceSort.Name ? "EA_Devices_SortName".Translate() : "EA_Devices_SortDraw".Translate();
            if (ConsoleTheme.Button(new Rect(x, r.y, 140f, r.height), sortLabel))
                model.Sort = model.Sort == DeviceSort.Name ? DeviceSort.ConsumptionDesc : DeviceSort.Name;
            x += 148f;

            if (ConsoleTheme.Button(new Rect(x, r.y, 100f, r.height), "EA_Devices_ActiveOnly".Translate(), true, model.ActiveOnly)) model.ActiveOnly = !model.ActiveOnly;
            x += 106f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 120f, r.height), "EA_Devices_ControllableOnly".Translate(), true, model.ControllableOnly)) model.ControllableOnly = !model.ControllableOnly;
            x += 126f;
            if (ConsoleTheme.Button(new Rect(x, r.y, 96f, r.height), "EA_Devices_Group".Translate(), true, model.Grouped)) model.Grouped = !model.Grouped;
        }

        private void DrawBulkBar(Rect r, Building_PowerManagementConsole console, PowerNetworkSnapshot snap, bool controls)
        {
            ConsoleTheme.Fill(r, ConsoleTheme.Panel);
            ConsoleTheme.Outline(r, ConsoleTheme.Border);
            float x = r.x + 10f;
            int selected = model.Selected.Count;
            ConsoleTheme.Label(new Rect(x, r.y, 120f, r.height), "EA_Devices_Selected".Translate(selected.Named("COUNT")),
                selected > 0 ? ConsoleTheme.Accent : ConsoleTheme.TextDim, GameFont.Tiny);
            x += 120f;
            if (ConsoleTheme.Button(new Rect(x, r.y + 3f, 110f, r.height - 6f), "EA_Devices_SelectVisible".Translate(), model.VisibleControllableCount() > 0))
            {
                for (int i = 0; i < model.Visible.Count; i++) if (model.Visible[i].Controllable) model.Selected.Add(model.Visible[i].ThingId);
            }
            x += 116f;
            if (ConsoleTheme.Button(new Rect(x, r.y + 3f, 80f, r.height - 6f), "EA_Devices_ClearSelection".Translate(), selected > 0)) model.Selected.Clear();
            x += 96f;

            bool canBulk = controls && selected > 0;
            if (ConsoleTheme.Button(new Rect(x, r.y + 3f, 130f, r.height - 6f), "EA_Devices_SelectedOn".Translate(), canBulk, false, ConsoleTheme.Good))
                RunBulk(console, SelectedBuildings(snap), true);
            x += 136f;
            if (ConsoleTheme.Button(new Rect(x, r.y + 3f, 130f, r.height - 6f), "EA_Devices_SelectedOff".Translate(), canBulk, false, ConsoleTheme.Critical))
                RunBulk(console, SelectedBuildings(snap), false);
            x += 146f;

            bool canCategory = controls && snap.Stats.ControllableCount > 0;
            if (ConsoleTheme.Button(new Rect(x, r.y + 3f, 160f, r.height - 6f), "EA_Devices_CategoryActions".Translate() + " ▾", canCategory))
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
            if (!controls)
                ConsoleTheme.Label(new Rect(r.xMax - 260f, r.y, 250f, r.height), "EA_Devices_ControlsOffline".Translate(), ConsoleTheme.Warn, GameFont.Tiny, TextAnchor.MiddleRight);
        }

        private void DrawHeaderRow(Rect r)
        {
            float x = r.x + CheckW;
            float nameW = r.width - CheckW - CatW - DrawW - SwitchW - ElecW - CtrlW;
            ConsoleTheme.Label(new Rect(x, r.y, nameW, r.height), "EA_Col_Device".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += nameW;
            ConsoleTheme.Label(new Rect(x, r.y, CatW, r.height), "EA_Col_Category".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += CatW;
            ConsoleTheme.Label(new Rect(x, r.y, DrawW - 8f, r.height), "EA_Col_Draw".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleRight); x += DrawW;
            ConsoleTheme.Label(new Rect(x + 8f, r.y, SwitchW, r.height), "EA_Col_Switch".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += SwitchW;
            ConsoleTheme.Label(new Rect(x, r.y, ElecW, r.height), "EA_Col_Electrical".Translate(), ConsoleTheme.TextDim, GameFont.Tiny); x += ElecW;
            ConsoleTheme.Label(new Rect(x, r.y, CtrlW, r.height), "EA_Col_Control".Translate(), ConsoleTheme.TextDim, GameFont.Tiny, TextAnchor.MiddleCenter);
        }

        private void DrawGroupHeader(Rect row, DeviceRow h, Building_PowerManagementConsole console, bool controls)
        {
            ConsoleTheme.Fill(row, ConsoleTheme.PanelRaised);
            ConsoleTheme.Fill(new Rect(row.x, row.y + 6f, 3f, row.height - 12f), ConsoleTheme.Accent);
            ConsoleTheme.Label(new Rect(row.x + 12f, row.y, 300f, row.height),
                DeviceClassifier.LabelKey(h.Category).Translate().ToString().ToUpperInvariant() + "  ·  " + h.HeaderCount + "  ·  " + PowerFormatting.Watts(h.HeaderWatts),
                ConsoleTheme.TextDim, GameFont.Tiny);
            // Select all controllable devices of this group with one click.
            var sel = new Rect(row.xMax - CtrlW - 120f, row.y + 3f, 110f, row.height - 6f);
            if (ConsoleTheme.Button(sel, "EA_Devices_SelectGroup".Translate()))
            {
                for (int i = 0; i < model.Visible.Count; i++)
                {
                    PowerDeviceRecord d = model.Visible[i];
                    if (d.Category == h.Category && d.Controllable) model.Selected.Add(d.ThingId);
                }
            }
        }

        private void DrawDeviceRow(Rect row, PowerDeviceRecord d, string watts, Building_PowerManagementConsole console, bool controls, int index)
        {
            bool selected = model.Selected.Contains(d.ThingId);
            if (index % 2 == 1) ConsoleTheme.Fill(row, ConsoleTheme.RowAlt);
            if (selected) ConsoleTheme.Fill(row, ConsoleTheme.RowSelected);
            if (Mouse.IsOver(row)) ConsoleTheme.Fill(row, ConsoleTheme.RowHover);

            float x = row.x;
            var check = new Rect(x + 4f, row.y + 4f, 20f, 20f);
            if (d.Controllable)
            {
                bool now = selected;
                Widgets.Checkbox(check.position, ref now, 20f);
                if (now != selected) { if (now) model.Selected.Add(d.ThingId); else model.Selected.Remove(d.ThingId); }
            }
            x += CheckW;

            float nameW = row.width - CheckW - CatW - DrawW - SwitchW - ElecW - CtrlW;
            var nameRect = new Rect(x, row.y, nameW - 6f, row.height);
            ConsoleTheme.Label(nameRect, d.Label, ConsoleTheme.TextColor);
            if (Widgets.ButtonInvisible(nameRect) && d.Building != null && d.Building.Spawned) CameraJumper.TryJumpAndSelect(d.Building);
            TooltipHandler.TipRegion(nameRect, "EA_Devices_JumpTip".Translate());
            x += nameW;

            ConsoleTheme.Label(new Rect(x, row.y, CatW, row.height), DeviceClassifier.LabelKey(d.Category).Translate(), ConsoleTheme.TextDim, GameFont.Tiny);
            x += CatW;
            var drawRect = new Rect(x, row.y, DrawW - 8f, row.height);
            ConsoleTheme.Label(drawRect, watts, d.IsActive ? ConsoleTheme.TextColor : ConsoleTheme.TextFaint, GameFont.Small, TextAnchor.MiddleRight);
            if (d.ConfiguredWatts.HasValue)
                TooltipHandler.TipRegion(drawRect, "EA_Devices_ConfiguredTip".Translate(PowerFormatting.Watts(d.ConfiguredWatts.Value).Named("WATTS")));
            x += DrawW;

            string sw; Color swc;
            switch (d.Switch)
            {
                case DeviceSwitchState.On: sw = "EA_Switch_On".Translate(); swc = ConsoleTheme.Good; break;
                case DeviceSwitchState.Off: sw = "EA_Switch_Off".Translate(); swc = ConsoleTheme.Critical; break;
                default: sw = "EA_Switch_None".Translate(); swc = ConsoleTheme.TextFaint; break;
            }
            ConsoleTheme.Pill(new Rect(x + 8f, row.y + 5f, SwitchW - 20f, row.height - 10f), sw, swc);
            x += SwitchW;

            string el; Color elc;
            switch (d.Electrical)
            {
                case DeviceElectricalState.Powered: el = "EA_Electrical_Powered".Translate(); elc = ConsoleTheme.Good; break;
                case DeviceElectricalState.BrokenDown: el = "EA_Electrical_BrokenDown".Translate(); elc = ConsoleTheme.Critical; break;
                default: el = "EA_Electrical_Unpowered".Translate(); elc = d.Switch == DeviceSwitchState.Off ? ConsoleTheme.TextDim : ConsoleTheme.Warn; break;
            }
            ConsoleTheme.Label(new Rect(x, row.y, ElecW, row.height), el, elc, GameFont.Tiny);
            x += ElecW;

            var ctrl = new Rect(x + 6f, row.y + 3f, CtrlW - 12f, row.height - 6f);
            if (!d.Controllable)
            {
                ConsoleTheme.Label(ctrl, "EA_Devices_ReadOnly".Translate(), ConsoleTheme.TextFaint, GameFont.Tiny, TextAnchor.MiddleCenter);
                TooltipHandler.TipRegion(ctrl, "EA_Devices_ReadOnlyTip".Translate());
            }
            else
            {
                bool on = d.Switch == DeviceSwitchState.On;
                string label = on ? "EA_Devices_TurnOff".Translate() : "EA_Devices_TurnOn".Translate();
                if (ConsoleTheme.Button(ctrl, label, controls, false, on ? ConsoleTheme.Critical : ConsoleTheme.Good))
                {
                    SwitchOutcome outcome = PowerDeviceController.SetSwitch(console, d.Building, !on);
                    console.Monitor.RefreshNow();
                    model.Invalidate();
                    if (outcome.Succeeded)
                    {
                        lastResult = null;
                        SoundDefOf.Tick_High.PlayOneShotOnCamera();
                    }
                    else
                    {
                        lastResult = DescribeFailure(d.Label, outcome);
                        lastResultColor = ConsoleTheme.Warn;
                        SoundDefOf.ClickReject.PlayOneShotOnCamera();
                    }
                }
            }
        }

        private void RunBulk(Building_PowerManagementConsole console, List<Building> targets, bool on)
        {
            BulkOperationResult result = PowerBulkController.Apply(console, targets, on);
            console.Monitor.RefreshNow();
            model.Invalidate();
            lastResult = Summarize(result);
            lastResultColor = result.Skipped + result.Failed > 0 ? ConsoleTheme.Warn : ConsoleTheme.Good;
            (result.Switched > 0 ? SoundDefOf.Tick_High : SoundDefOf.Tick_Low).PlayOneShotOnCamera();
        }

        private List<Building> SelectedBuildings(PowerNetworkSnapshot snap)
        {
            var list = new List<Building>();
            for (int i = 0; i < snap.Devices.Count; i++)
                if (model.Selected.Contains(snap.Devices[i].ThingId)) list.Add(snap.Devices[i].Building);
            return list;
        }

        private static List<Building> CategoryBuildings(PowerNetworkSnapshot snap, DeviceCategory category)
        {
            var list = new List<Building>();
            for (int i = 0; i < snap.Devices.Count; i++)
                if (snap.Devices[i].Category == category && snap.Devices[i].Controllable) list.Add(snap.Devices[i].Building);
            return list;
        }

        public static string Summarize(BulkOperationResult r)
        {
            var sb = new StringBuilder();
            sb.Append((r.TargetOn ? "EA_Bulk_SummaryOn" : "EA_Bulk_SummaryOff").Translate(r.Switched.Named("COUNT")));
            if (r.AlreadyInState > 0) sb.Append("  ·  ").Append("EA_Bulk_Already".Translate(r.AlreadyInState.Named("COUNT")));
            if (r.Skipped > 0)
            {
                sb.Append("  ·  ").Append("EA_Bulk_Skipped".Translate(r.Skipped.Named("COUNT"))).Append(" (");
                bool first = true;
                foreach (KeyValuePair<ControlCheck, int> kv in r.SkipReasons)
                {
                    if (!first) sb.Append(", ");
                    sb.Append(PowerControlValidator.LabelKey(kv.Key).Translate()).Append(" ×").Append(kv.Value);
                    first = false;
                }
                sb.Append(")");
            }
            if (r.Failed > 0) sb.Append("  ·  ").Append("EA_Bulk_Failed".Translate(r.Failed.Named("COUNT")));
            return sb.ToString();
        }

        private static string DescribeFailure(string label, SwitchOutcome o)
        {
            string reason = o.Result == SwitchResult.Refused
                ? PowerControlValidator.LabelKey(o.Check).Translate().ToString()
                : PowerDeviceController.LabelKey(o.Result).Translate().ToString();
            return "EA_Devices_SwitchFailed".Translate(label.Named("DEVICE"), reason.Named("REASON"));
        }
    }
}
