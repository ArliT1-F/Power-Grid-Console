using UnityEngine;
using Verse;

namespace EnergeticsApplied
{
    /// <summary>
    /// Shared palette and drawing primitives for the console: a dark control-room look with one
    /// amber accent and status colours reserved for meaning (green ok, amber warn, red critical).
    /// Every helper restores GUI colour, font and anchor so panels cannot leak state into each other.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class ConsoleTheme
    {
        public static readonly Color Background = Hex(0x111417);
        public static readonly Color Panel = Hex(0x191D21);
        public static readonly Color PanelRaised = Hex(0x20252A);
        public static readonly Color RowAlt = Hex(0x1C2125);
        public static readonly Color RowHover = Hex(0x262D33);
        public static readonly Color RowSelected = new Color(0.95f, 0.66f, 0.23f, 0.12f);
        public static readonly Color Border = Hex(0x2E353C);
        public static readonly Color TextColor = Hex(0xD9DEE3);
        public static readonly Color TextDim = Hex(0x8A949E);
        public static readonly Color TextFaint = Hex(0x5C656E);
        public static readonly Color Accent = Hex(0xF2A93B);
        public static readonly Color Good = Hex(0x5FBF7A);
        public static readonly Color Warn = Hex(0xE0B341);
        public static readonly Color Critical = Hex(0xE05A4F);
        public static readonly Color Info = Hex(0x5A9FD6);

        public const float Pad = 12f;
        public const float RowHeight = 28f;
        public const float HeaderHeight = 30f;

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);

        public static Color SeverityColor(AlertSeverity s) => s == AlertSeverity.Critical ? Critical : s == AlertSeverity.Warning ? Warn : Info;

        public static void Fill(Rect r, Color c) => Widgets.DrawBoxSolid(r, c);

        public static void Outline(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            Widgets.DrawBox(r, 1);
            GUI.color = old;
        }

        public static void PanelBox(Rect r)
        {
            Fill(r, Panel);
            Outline(r, Border);
        }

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

        /// <summary>Small uppercase section caption with an accent tick.</summary>
        public static void Caption(Rect r, string text)
        {
            Fill(new Rect(r.x, r.y + 6f, 3f, r.height - 12f), Accent);
            Label(new Rect(r.x + 9f, r.y, r.width - 9f, r.height), text.ToUpperInvariant(), TextDim, GameFont.Tiny);
        }

        /// <summary>A metric tile: caption, large value, optional sub-line, optional colour stripe.</summary>
        public static void Tile(Rect r, string caption, string value, string sub, Color valueColor)
        {
            Fill(r, PanelRaised);
            Outline(r, Border);
            Fill(new Rect(r.x, r.y, 3f, r.height), valueColor);
            Label(new Rect(r.x + 12f, r.y + 6f, r.width - 18f, 18f), caption.ToUpperInvariant(), TextDim, GameFont.Tiny);
            Label(new Rect(r.x + 12f, r.y + 22f, r.width - 18f, 32f), value, valueColor, GameFont.Medium);
            if (!sub.NullOrEmpty())
                Label(new Rect(r.x + 12f, r.yMax - 22f, r.width - 18f, 18f), sub, TextDim, GameFont.Tiny);
        }

        /// <summary>Rounded-looking status pill.</summary>
        public static void Pill(Rect r, string text, Color color)
        {
            Fill(r, new Color(color.r, color.g, color.b, 0.16f));
            Outline(r, new Color(color.r, color.g, color.b, 0.55f));
            Label(r, text, color, GameFont.Tiny, TextAnchor.MiddleCenter);
        }

        /// <summary>Horizontal charge bar with a background track.</summary>
        public static void Bar(Rect r, float fraction, Color color)
        {
            Fill(r, Hex(0x0C0E10));
            Outline(r, Border);
            float f = fraction < 0f ? 0f : fraction > 1f ? 1f : fraction;
            if (f > 0f) Fill(new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * f, r.height - 2f), color);
        }

        public static Color ChargeColor(float fraction, float low, float critical)
        {
            if (fraction < critical) return Critical;
            if (fraction < low) return Warn;
            return Good;
        }

        /// <summary>Flat button in the console style. Returns true when clicked and enabled.</summary>
        public static bool Button(Rect r, string text, bool enabled = true, bool active = false, Color? accent = null)
        {
            Color a = accent ?? Accent;
            bool over = enabled && Mouse.IsOver(r);
            Fill(r, active ? new Color(a.r, a.g, a.b, 0.22f) : over ? RowHover : PanelRaised);
            Outline(r, active ? a : over ? new Color(a.r, a.g, a.b, 0.7f) : Border);
            Label(r, text, enabled ? (active ? a : TextColor) : TextFaint, GameFont.Small, TextAnchor.MiddleCenter);
            if (!enabled) return false;
            return Widgets.ButtonInvisible(r);
        }

        public static void Centered(Rect r, string title, string body)
        {
            Label(new Rect(r.x, r.center.y - 34f, r.width, 32f), title, TextColor, GameFont.Medium, TextAnchor.MiddleCenter);
            Label(new Rect(r.x + 40f, r.center.y, r.width - 80f, 60f), body, TextDim, GameFont.Small, TextAnchor.UpperCenter);
        }
    }
}
