using UnityEngine;

namespace Hardscope
{
    /// <summary>The palette. White on oiled steel, one amber; gold only for a kill by headshot. Green only where a number gets better, with red for worse. Red belongs to enemies in multiplayer and to blood in Zombies.</summary>
    public static class Style
    {
        public static readonly Color
            Paper = Hex(0xECE9E1), Steel = Hex(0xA7AEAC), Faint = Hex(0x747B7A), Ink = Hex(0x0B0E0F), Amber = Hex(0xF2A52E), Gold = Hex(0xFFC64A),
            Friend = Hex(0x93C4E4), Foe = Hex(0xEE5A42), Gain = Hex(0x8CC97F), Bone = Hex(0xDCD1B8), Blood = Hex(0xB02A1B), DryBlood = Hex(0x7D1C12);

        public const float Margin = 40f;
        public static Color A(this Color c, float a) { c.a = a; return c; }
        static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        /// <summary>How the local player should see this actor.</summary>
        public static Color Of(Actor a)
        {
            if (!a) return Steel; var me = Local.Actor;
            if (a == me) return Amber;
            if (me) return me.IsHostileTo(a) ? Foe : Friend;
            return a.Team == Team.Bravo ? Foe : a.Team == Team.Alpha ? Friend : Paper;
        }
        public static Color Of(Team t, Team mine) => t == Team.None ? Paper : t == (mine == Team.None ? Team.Alpha : mine) ? Friend : Foe;
    }

    public static class Ease
    {
        public static float Out(float t) { t = 1 - Mathf.Clamp01(t); return 1 - t * t * t; }
        public static float In(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// <summary>Overshoots once and settles.</summary>
        public static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + 2.4f * t * t * t + 1.4f * t * t; }
        /// <summary>0 to 1 as x runs from a to b.</summary>
        public static float Ramp(float x, float a, float b) => Mathf.Clamp01((x - a) / (b - a));
    }

    /// <summary>Menu time: keeps running while the game is paused, and follows the fixed step of test captures.</summary>
    public static class UiTime { public static float Delta => Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f); }
}
