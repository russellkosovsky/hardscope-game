using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Flags in the world: letter, distance, owner's colour, capture progress as a ring. Off screen they wait at the edge with an arrow.</summary>
    public class ObjectiveMarkers : HudPart
    {
        class Mark { public RectTransform Root, Turn; public CanvasGroup Fade; public Shape Plate, Ring, Back; public TextMeshProUGUI Id, Dist; public IObjective Seen; public int Metres = -1; public Vector2 At; }
        readonly Mark[] _marks = new Mark[4]; const float Dark = 0.92f; // less lets the sand through and a red letter drowns in it
        public ObjectiveMarkers(RectTransform parent)
        {
            for (var i = 0; i < 4; i++)
            {
                var m = new Mark { Root = Ui.Rect(parent, "Objective", Ui.Center, Vector2.zero, new Vector2(48, 48), Ui.Center) }; m.Fade = m.Root.Fader(); m.Turn = Pointer(m.Root, Style.Paper);
                m.Plate = Ui.Box(m.Root, "Plate", Style.Ink.A(Dark), 21); m.Plate.Place(Ui.Center, Vector2.zero, new Vector2(42, 42)); m.Back = Ui.Ring(m.Root, "Back", Style.Paper.A(0.35f), 2.4f); m.Back.Place(Ui.Center, Vector2.zero, new Vector2(46, 46)); m.Ring = Ui.Ring(m.Root, "Progress", Style.Paper, 4.6f); m.Ring.Place(Ui.Center, Vector2.zero, new Vector2(48, 48)); m.Id = Ui.Text(m.Root, "Id", "", 28, Style.Paper, Face.Display, TextAlignmentOptions.Capline); m.Id.Fill();
                m.Dist = Ui.Text(m.Root, "Distance", "", 17, Style.Paper, Face.Text, TextAlignmentOptions.Capline, true); m.Dist.Place(Ui.Center, new Vector2(0, -36), new Vector2(80, 18)); m.Root.Show(false); _marks[i] = m;
            }
        }
        /// <summary>The arc round a marker at the edge that says which way it is.</summary>
        public static RectTransform Pointer(RectTransform on, Color c) { var turn = Ui.Rect(on, "Pointer", Ui.Center, Vector2.zero, Vector2.zero); foreach (var (colour, thick, wide) in new[] { (Style.Ink.A(0.6f), 9f, 0.10f), (c, 5f, 0f) }) { var p = Ui.Ring(turn, "Arrow", colour, thick); p.Place(Ui.Center, Vector2.zero, Vector2.one * (61 + thick)); p.Start = -0.32f - wide; p.Length = 0.64f + 2 * wide; p.Fade = 0.5f; } return turn; }
        /// <summary>The HUD outlives the scene; the flags do not.</summary>
        public override void Clear() { foreach (var m in _marks) Drop(m); }
        static void Drop(Mark m) { m.Seen = null; m.Metres = -1; m.Root.Show(false); }
        public override void Tick(float dt)
        {
            var os = Match.Current?.Objectives; var n = HudState.Alive && Match.Current is { Phase: MatchPhase.Playing or MatchPhase.Warmup } ? os?.Count ?? 0 : 0; var mine = Local.Actor ? Local.Actor.Team : Team.Alpha;
            for (var i = 0; i < 4; i++)
            {
                var m = _marks[i]; m.Root.Show(i < n); if (i >= n) continue; var o = os[i]; if (m.Seen != o) { m.Seen = o; m.Id.text = o.Label; } var own = Style.Of(o.Owner, mine); m.Id.color = own; m.Back.color = own.A(0.5f);
                var busy = o.Progress > 0.001f && o.Progress < 0.999f; m.Ring.enabled = busy || o.Owner != Team.None; m.Ring.Length = busy ? o.Progress * Mathf.PI * 2 : 7; m.Ring.color = busy ? Style.Of(o.Capturing == Team.None ? o.Owner : o.Capturing, mine) : own;
                var contested = busy && o.Owner == mine && o.Capturing != mine && o.Capturing != Team.None; m.Plate.color = contested && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? Style.Foe.A(0.6f) : Style.Ink.A(Dark);
            }
        }
        /// <summary>The corners belong to the minimap, the kill feed, the streaks and the ammo. Side of the screen, then the width and height to stay out of, marker included.</summary>
        static readonly (int x, int y, float w, float h)[] Corners = { (-1, 1, 330, 340), (1, 1, 640, 270), (-1, -1, 500, 230), (1, -1, 290, 406) };
        /// <summary>Where a marker for this place stands, from the middle of the screen. off: the place itself is not in the picture, and the marker waits at the edge.</summary>
        public static Vector2 OnScreen(Camera cam, Vector2 screen, Vector3 at, out bool off)
        {
            var half = screen * 0.5f; var hud = Mathf.Min(half.x, half.y * 2f); // the HUD's own half width, see HudRoot.Track
            var edge = new Vector2(Mathf.Min(half.x - 90, half.y * 1.55f), half.y - 150); var v = cam.WorldToViewportPoint(at); var p = new Vector2((v.x - 0.5f) * screen.x, (v.y - 0.5f) * screen.y); var behind = v.z < 0; if (behind) p = -p; if (behind && p.y > -edge.y * 0.4f) p.y = -edge.y * 0.4f;
            var over = Mathf.Max(Mathf.Abs(p.x) / edge.x, Mathf.Abs(p.y) / edge.y); off = behind || over > 1; if (off) p /= Mathf.Max(over, 0.01f); foreach (var c in Corners) if (p.x * c.x > hud - c.w && p.y * c.y > half.y - c.h) p.y = c.y * (half.y - c.h); return p;
        }
        public override void Track(Camera cam, Vector2 screen)
        {
            foreach (var m in _marks)
            {
                if (m.Seen == null || !m.Root.gameObject.activeSelf) continue; if (m.Seen is Object o && !o) { Drop(m); continue; } var p = OnScreen(cam, screen, m.Seen.Position + Vector3.up * 2.4f, out var off); m.Root.anchoredPosition = p; m.Turn.Show(off); if (off) m.Turn.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg);
                var d = Mathf.RoundToInt(Vector3.Distance(cam.transform.position, m.Seen.Position)); if (d != m.Metres) { m.Metres = d; m.Dist.SetText("{0} m", d); }
                // Out of the way of the sights.
                var near = Mathf.Clamp01((p.magnitude - 40) / 90); m.Fade.Alpha(off ? 0.95f : Mathf.Lerp(0.35f, 1f, near) * Mathf.Lerp(1, near, HudState.AdsProgress * 0.7f));
            }
        }
    }
}
