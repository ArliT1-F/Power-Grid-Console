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

        public const float RowHeight = 26f;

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

        /// <summary>Section heading in vanilla's small-caps-free style with a divider line underneath.</summary>
        public static float Heading(Rect r, string text)
        {
            Label(new Rect(r.x, r.y, r.width, 24f), text, TextColor, GameFont.Small);
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.2f);
            Widgets.DrawLineHorizontal(r.x, r.y + 24f, r.width);
            GUI.color = old;
            return 28f;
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

        public static void Empty(Rect r, string title, string body)
        {
            Label(new Rect(r.x + 20f, r.y + r.height * 0.32f, r.width - 40f, 28f), title, TextColor, GameFont.Medium, TextAnchor.MiddleCenter);
            Label(new Rect(r.x + 30f, r.y + r.height * 0.32f + 32f, r.width - 60f, 80f), body, TextDim, GameFont.Small, TextAnchor.UpperCenter);
        }
    }
}
