using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// One thing a hand does at a gun: pull the pump, work the bolt, feed a round, change the magazine. The paths are those of the first-person clips, relative to the gun (Tools/characters/gunwork.py writes them to GunTakes.cs),
    /// so a soldier does outside what the player sees in his own hands, in the same time.
    /// </summary>
    public sealed class GunTake
    {
        const int Size = 12; readonly float[] _k; readonly int _last;
        public readonly string Gun, Name; public readonly float Seconds;
        /// <summary>The right hand does it, otherwise the left.</summary>
        public readonly bool Right;
        /// <summary>When the magazine leaves the gun and when it is back in it, 0 to 1. Both 0: there is none in it.</summary>
        public readonly float Leave, Back; readonly Moment _taken, _given;
        public GunTake(string gun, string name, float seconds, bool right, float[] keys, float leave = 0f, float back = 0f)
        {
            Gun = gun; Name = name; Seconds = seconds; Right = right; _k = keys; _last = keys.Length / Size - 1; Leave = leave; Back = back; if (back > 0f) { _taken = At(leave); _given = At(back); }
        }
        /// <summary>A magazine sits still in the hand that holds it. Where the gun's own space would be if the gun had gone along: exact when it leaves and when it goes in. by: 0 the one taken out, 1 the new one.</summary>
        public void Held(Vector3 wrist, Quaternion turn, float by, out Vector3 at, out Quaternion q) { q = turn * Quaternion.Inverse(Quaternion.Slerp(_taken.Turn, _given.Turn, by)); at = wrist - q * Vector3.Lerp(_taken.Hand, _given.Hand, by); }

        /// <summary>A moment of it: the wrist, how far pump or bolt are back (metres, negative) and turned up (degrees), and how the gun sways in the hands (axis times degrees).</summary>
        public struct Moment { public Vector3 Hand, Sway; public Quaternion Turn; public float Back, Lift; }
        /// <param name="t">0 to 1</param>
        public Moment At(float t)
        {
            var f = Mathf.Clamp01(t) * _last; var i = Mathf.Min((int)f, _last - 1); f -= i; var a = i * Size; var b = a + Size; var k = _k; Moment m;
            m.Hand = Vector3.Lerp(new Vector3(k[a], k[a + 1], k[a + 2]), new Vector3(k[b], k[b + 1], k[b + 2]), f); m.Turn = Quaternion.Slerp(new Quaternion(k[a + 3], k[a + 4], k[a + 5], k[a + 6]), new Quaternion(k[b + 3], k[b + 4], k[b + 5], k[b + 6]), f);
            m.Back = Mathf.Lerp(k[a + 7], k[b + 7], f); m.Lift = Mathf.Lerp(k[a + 8], k[b + 8], f); m.Sway = Vector3.Lerp(new Vector3(k[a + 9], k[a + 10], k[a + 11]), new Vector3(k[b + 9], k[b + 10], k[b + 11]), f); return m;
        }
        public static GunTake Of(WeaponDef gun, string name, bool? right = null) { if (gun) foreach (var t in GunTakes.All) if (t.Gun == gun.id && t.Name == name && (right ?? t.Right) == t.Right) return t; return null; }
    }
}
