using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Vanilla-style drawing helpers for the console tab: vanilla menu sections, highlights, buttons
    /// and fillable bars, plus a restrained set of status colours (green ok, yellow warning, red
    /// critical) used only where they carry meaning. Every helper restores GUI state.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class ConsoleTheme
    {
        public static readonly Color TextColor = Color.white;
        public static readonly Color TextDim = new Color(0.68f, 0.68f, 0.68f);
        public static readonly Color TextFaint = new Color(0.48f, 0.48f, 0.48f);
        public static readonly Color Good = new Color(0.47f, 0.82f, 0.47f);
        public static readonly Color Warn = new Color(0.94f, 0.80f, 0.36f);
        public static readonly Color Critical = new Color(0.94f, 0.42f, 0.36f);
        public static readonly Color Info = new Color(0.60f, 0.78f, 0.96f);

        public static readonly Texture2D BarGood = SolidColorMaterials.NewSolidColorTexture(new Color(0.30f, 0.55f, 0.30f));
        public static readonly Texture2D BarWarn = SolidColorMaterials.NewSolidColorTexture(new Color(0.62f, 0.52f, 0.20f));
        public static readonly Texture2D BarCritical = SolidColorMaterials.NewSolidColorTexture(new Color(0.62f, 0.24f, 0.20f));
        public static readonly Texture2D BarBackground = SolidColorMaterials.NewSolidColorTexture(new Color(0.08f, 0.08f, 0.08f));

        // Solid status chips and thin meters, in the dense "vanilla, just tidier" style of the inspect pane.
        public static readonly Color ChipGood = new Color(0.20f, 0.43f, 0.20f);
        public static readonly Color ChipWarn = new Color(0.52f, 0.42f, 0.12f);
        public static readonly Color ChipCritical = new Color(0.55f, 0.19f, 0.16f);
        public static readonly Color ChipNeutral = new Color(0.33f, 0.33f, 0.33f);
        public static readonly Color MeterFill = new Color(0.56f, 0.76f, 0.45f);
        public static readonly Color MeterTrack = new Color(0.13f, 0.13f, 0.13f);
        public static readonly Color MeterWarn = new Color(0.90f, 0.75f, 0.35f);
        public static readonly Color MeterBad = new Color(0.86f, 0.45f, 0.38f);
        public static readonly Color Divider = new Color(1f, 1f, 1f, 0.12f);

        public static Color ChargeMeter(float fraction, float low, float critical) => fraction < critical ? MeterBad : fraction < low ? MeterWarn : MeterFill;

        public const float RowHeight = 24f;

        public static Color SeverityColor(AlertSeverity s) => s == AlertSeverity.Critical ? Critical : s == AlertSeverity.Warning ? Warn : Info;

        public static Color ChargeColor(float fraction, float low, float critical) => fraction < critical ? Critical : fraction < low ? Warn : Good;

        public static Texture2D ChargeBar(float fraction, float low, float critical) => fraction < critical ? BarCritical : fraction < low ? BarWarn : BarGood;

        public static void Label(Rect r, string text, Color color, GameFont font = GameFont.Small, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;
            Text.Font = font;
            Text.Anchor = anchor;
            GUI.color = color;
            Widgets.Label(r, text);
            GUI.color = oldColor;
            Text.Anchor = oldAnchor;
            Text.Font = oldFont;
        }

        /// <summary>"Caption ............ value" row, the way vanilla stat panels read.</summary>
        public static void StatRow(Rect r, string caption, string value, Color valueColor, string tip = null)
        {
            Widgets.DrawHighlightIfMouseover(r);
            Label(new Rect(r.x + 4f, r.y, r.width * 0.55f, r.height), caption, TextDim);
            Label(new Rect(r.x + r.width * 0.45f, r.y, r.width * 0.55f - 4f, r.height), value, valueColor, GameFont.Small, TextAnchor.MiddleRight);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        public static void Bar(Rect r, float fraction, Texture2D fill)
        {
            Widgets.FillableBar(r, Mathf.Clamp01(fraction), fill, BarBackground, true);
        }

        /// <summary>Vanilla button; disabled buttons are drawn inactive and do nothing.</summary>
        public static bool Button(Rect r, string text, bool enabled = true)
        {
            return Widgets.ButtonText(r, text, true, true, enabled) && enabled;
        }

        /// <summary>Alternating row background plus hover highlight, as vanilla lists do.</summary>
        public static void Row(Rect r, int index, bool selected = false)
        {
            if (index % 2 == 1) Widgets.DrawLightHighlight(r);
            if (selected) Widgets.DrawHighlightSelected(r);
            Widgets.DrawHighlightIfMouseover(r);
        }

        /// <summary>Large name plus a dim subtitle on one line, like the inspect pane's "Name, Title".</summary>
        public static void Title(Rect r, string title, string subtitle)
        {
            GameFont old = Text.Font;
            Text.Font = GameFont.Medium;
            float w = Mathf.Min(Text.CalcSize(title).x + 4f, r.width);
            Text.Font = old;
            Label(new Rect(r.x, r.y, w, r.height), title, TextColor, GameFont.Medium);
            if (!subtitle.NullOrEmpty())
                Label(new Rect(r.x + w + 2f, r.y + 2f, r.width - w - 2f, r.height), ", " + subtitle, TextDim, GameFont.Medium);
        }

        /// <summary>Solid-fill status chip ("Online", "2 alerts"). Returns its width so chips can be laid out in a row.</summary>
        public static float Chip(float x, float y, float h, string text, Color fill, string tip = null)
        {
            GameFont old = Text.Font;
            Text.Font = GameFont.Small;
            float w = Text.CalcSize(text).x + 14f;
            Text.Font = old;
            var r = new Rect(x, y, w, h);
            Widgets.DrawBoxSolid(r, fill);
            Label(new Rect(r.x + 7f, r.y, r.width - 7f, r.height), text, TextColor);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
            return w;
        }

        /// <summary>Thin meter on a dark track, as the needs list draws them.</summary>
        public static void ThinBar(Rect r, float fraction, Color fill)
        {
            var track = new Rect(r.x, r.center.y - 3f, r.width, 6f);
            Widgets.DrawBoxSolid(track, MeterTrack);
            Widgets.DrawBoxSolid(new Rect(track.x, track.y, track.width * Mathf.Clamp01(fraction), track.height), fill);
        }

        /// <summary>"Label  ▬▬▬▬▬▬▬▬  value" row with a thin meter, like the needs list.</summary>
        public static void MeterRow(Rect r, string caption, float fraction, Color fill, string value, Color valueColor, string tip = null)
        {
            Widgets.DrawHighlightIfMouseover(r);
            float capW = r.width * 0.34f, valW = r.width * 0.24f;
            Label(new Rect(r.x + 4f, r.y, capW, r.height), caption, TextDim);
            ThinBar(new Rect(r.x + capW + 6f, r.y, r.width - capW - valW - 12f, r.height), fraction, fill);
            Label(new Rect(r.xMax - valW - 4f, r.y, valW, r.height), value, valueColor, GameFont.Small, TextAnchor.MiddleRight);
            if (!tip.NullOrEmpty()) TooltipHandler.TipRegion(r, tip);
        }

        /// <summary>Small dim section caption with a hairline under it; returns the height used.</summary>
        public static float Section(Rect r, string text)
        {
            Label(new Rect(r.x + 2f, r.y, r.width, 20f), text, TextDim, GameFont.Tiny);
            Widgets.DrawBoxSolid(new Rect(r.x, r.y + 19f, r.width, 1f), Divider);
            return 22f;
        }

        public static void VerticalDivider(float x, float y, float h) => Widgets.DrawBoxSolid(new Rect(x, y, 1f, h), Divider);

        public static void Empty(Rect r, string title, string body)
        {
            Label(new Rect(r.x + 20f, r.y + r.height * 0.32f, r.width - 40f, 28f), title, TextColor, GameFont.Medium, TextAnchor.MiddleCenter);
            Label(new Rect(r.x + 30f, r.y + r.height * 0.32f + 32f, r.width - 60f, 80f), body, TextDim, GameFont.Small, TextAnchor.UpperCenter);
        }
    }
}
