using RimWorld;
using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>Current conditions first, then recent resolved episodes, newest first.</summary>
    public sealed class Panel_Alerts
    {
        private Vector2 scroll;

        public void Draw(Rect r, CompPowerNetworkMonitor monitor, PowerNetworkSnapshot snap)
        {
            var history = monitor.Alerts.History;
            if (!EnergeticsAppliedMod.Settings.AlertsEnabled)
            {
                ConsoleTheme.PanelBox(r);
                ConsoleTheme.Centered(r, "EA_State_AlertsDisabled".Translate(), "EA_State_AlertsDisabled_Desc".Translate());
                return;
            }
            if (history.Count == 0)
            {
                ConsoleTheme.PanelBox(r);
                ConsoleTheme.Centered(r, "EA_State_NoAlerts".Translate(), "EA_State_NoAlerts_Desc".Translate());
                return;
            }

            ConsoleTheme.PanelBox(r);
            var inner = r.ContractedBy(10f);
            const float cardH = 66f, gap = 6f;
            var view = new Rect(0f, 0f, inner.width - 16f, history.Count * (cardH + gap) + 60f);
            Widgets.BeginScrollView(inner, ref scroll, view);
            float y = 0f;
            int now = Find.TickManager.TicksGame;
            bool drewActiveCaption = false, drewHistoryCaption = false;
            // Two passes keep active alerts on top without allocating a sorted copy.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < history.Count; i++)
                {
                    PowerAlert a = history[i];
                    if ((pass == 0) != a.Active) continue;
                    if (pass == 0 && !drewActiveCaption) { ConsoleTheme.Caption(new Rect(0f, y, view.width, 24f), "EA_Alerts_Current".Translate()); y += 28f; drewActiveCaption = true; }
                    if (pass == 1 && !drewHistoryCaption) { ConsoleTheme.Caption(new Rect(0f, y, view.width, 24f), "EA_Alerts_History".Translate()); y += 28f; drewHistoryCaption = true; }
                    DrawCard(new Rect(0f, y, view.width, cardH), a, snap, now);
                    y += cardH + gap;
                }
            }
            Widgets.EndScrollView();
        }

        private static void DrawCard(Rect r, PowerAlert a, PowerNetworkSnapshot snap, int now)
        {
            Color sev = ConsoleTheme.SeverityColor(a.Severity);
            Color tone = a.Active ? sev : ConsoleTheme.TextFaint;
            ConsoleTheme.Fill(r, ConsoleTheme.PanelRaised);
            ConsoleTheme.Outline(r, ConsoleTheme.Border);
            ConsoleTheme.Fill(new Rect(r.x, r.y, 4f, r.height), tone);

            ConsoleTheme.Pill(new Rect(r.x + 14f, r.y + 8f, 84f, 20f), ("EA_Severity_" + a.Severity).Translate(), tone);
            ConsoleTheme.Label(new Rect(r.x + 108f, r.y + 6f, r.width - 360f, 24f), PowerAlert.TitleKey(a.Type).Translate(), a.Active ? ConsoleTheme.TextColor : ConsoleTheme.TextDim);
            ConsoleTheme.Label(new Rect(r.x + 14f, r.y + 32f, r.width - 360f, 30f), PowerAlert.DescriptionKey(a.Type).Translate(), ConsoleTheme.TextDim, GameFont.Tiny);

            float rx = r.xMax - 240f;
            string condition = a.Active ? PowerAlertNotifier.DetailText(a) : "—";
            ConsoleTheme.Label(new Rect(rx, r.y + 6f, 230f, 18f), "EA_Alerts_Condition".Translate(condition.Named("VALUE")), a.Active ? sev : ConsoleTheme.TextFaint, GameFont.Tiny);
            string network = a.Type == PowerAlertType.NetworkDisconnected ? "EA_Alerts_NetworkNone".Translate().ToString()
                : a.NetworkId == snap.NetworkId && snap.IsConnected ? "EA_Alerts_NetworkThis".Translate().ToString() : "EA_Alerts_NetworkPrevious".Translate().ToString();
            ConsoleTheme.Label(new Rect(rx, r.y + 24f, 230f, 18f), "EA_Alerts_Network".Translate(network.Named("VALUE")), ConsoleTheme.TextDim, GameFont.Tiny);
            string status;
            if (a.Active) status = "EA_Alerts_ActiveFor".Translate((now - a.StartTick).ToStringTicksToPeriod().Named("TIME"));
            else if (a.EndedQuietly) status = "EA_Alerts_Cleared".Translate((now - a.EndTick).ToStringTicksToPeriod().Named("TIME"));
            else status = "EA_Alerts_Resolved".Translate((now - a.EndTick).ToStringTicksToPeriod().Named("TIME"));
            ConsoleTheme.Label(new Rect(rx, r.y + 42f, 230f, 18f), status, a.Active ? ConsoleTheme.TextColor : ConsoleTheme.Good, GameFont.Tiny);
        }
    }
}
