using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// The friends in Zombies. Top left who they are and what they have, or how long somebody who is down can still be helped. In the world a cross over whoever lies there, with the way to it at the edge of the screen,
    /// and over those on their feet only the name. Alone nothing of it is ever there.
    /// </summary>
    public class MatesPart : HudPart
    {
        class Row { public RectTransform Root; public Shape Post, Back, Ring; public TextMeshProUGUI Name, Right; public string Shown; public int Said = int.MinValue, Kind = -1; }
        class Mark { public RectTransform Root, Plate, Turn; public CanvasGroup Fade; public Shape Ring; public TextMeshProUGUI Name, Dist; public string Shown; public int Metres = -1; public bool Down, Off; public Actor Body; }
        const int N = Online.NightPeople - 1; const float H = 36, Wide = 300; readonly Row[] _rows = new Row[N]; readonly Mark[] _marks = new Mark[N];
        public MatesPart(RectTransform rows, RectTransform world)
        {
            for (var i = 0; i < N; i++)
            {
                var r = _rows[i] = new Row { Root = Ui.Rect(rows, "Mate", Ui.TopLeft, new Vector2(Style.Margin, -Style.Margin - i * H), new Vector2(Wide, H - 6)) }; Ui.Shade(r.Root, "Ground", 0.42f, Ui.Left, new Vector2(-40, 0), new Vector2(Wide + 80, H * 1.7f)); r.Post = Ui.Line(r.Root, "Post", Style.Friend); r.Post.Place(Ui.Left, new Vector2(10, 0), new Vector2(5, H - 12));
                r.Back = Ui.Ring(r.Root, "Back", Style.Paper.A(0.3f), 3); r.Back.Place(Ui.Left, new Vector2(12, 0), new Vector2(24, 24), Ui.Center); r.Ring = Ui.Ring(r.Root, "Ring", Style.Foe, 4.4f); r.Ring.Place(Ui.Left, new Vector2(12, 0), new Vector2(26, 26), Ui.Center);
                r.Name = Ui.Text(r.Root, "Name", "", 24, Style.Paper, Face.Text, TextAlignmentOptions.CaplineLeft, true); r.Name.Place(Ui.Left, new Vector2(34, 0), new Vector2(190, 28), Ui.Left); r.Name.overflowMode = TextOverflowModes.Ellipsis; r.Right = Ui.Text(r.Root, "Right", "", 24, Style.Bone, Face.Numerals, TextAlignmentOptions.CaplineRight, true); r.Right.Place(Ui.Right, Vector2.zero, new Vector2(150, 28), Ui.Right); r.Root.Show(false);
                var m = _marks[i] = new Mark { Root = Ui.Rect(world, "Mate mark", Ui.Center, Vector2.zero, new Vector2(48, 48), Ui.Center) }; m.Fade = m.Root.Fader(); m.Plate = Ui.Rect(m.Root, "Down", Ui.Center, Vector2.zero, new Vector2(48, 48), Ui.Center); m.Turn = ObjectiveMarkers.Pointer(m.Plate, Style.Bone); Ui.Box(m.Plate, "Plate", Style.Ink.A(0.92f), 21).Place(Ui.Center, Vector2.zero, new Vector2(42, 42)); var b = Ui.Ring(m.Plate, "Back", Style.Paper.A(0.3f), 2.4f); b.Place(Ui.Center, Vector2.zero, new Vector2(46, 46)); m.Ring = Ui.Ring(m.Plate, "Left", Style.Foe, 4.6f); m.Ring.Place(Ui.Center, Vector2.zero, new Vector2(48, 48)); Cross(m.Plate, 20, 7, Style.Bone);
                m.Name = Ui.Text(m.Root, "Name", "", 20, Style.Bone, Face.Text, TextAlignmentOptions.Capline, true).Contour(0.5f); m.Name.Place(Ui.Center, new Vector2(0, 40), new Vector2(260, 24), Ui.Center); m.Dist = Ui.Text(m.Plate, "Distance", "", 18, Style.Bone, Face.Text, TextAlignmentOptions.Capline, true).Contour(0.5f); m.Dist.Place(Ui.Center, new Vector2(0, -38), new Vector2(100, 20), Ui.Center); m.Root.Show(false);
            }
        }
        /// <summary>The sign for "help me up", here and in the panel of whoever is down.</summary>
        public static void Cross(RectTransform on, float size, float thick, Color c) { Ui.Box(on, "Cross", c, 1.5f).Place(Ui.Center, Vector2.zero, new Vector2(size, thick), Ui.Center); Ui.Box(on, "Cross", c, 1.5f).Place(Ui.Center, Vector2.zero, new Vector2(thick, size), Ui.Center); }
        public override void Clear() { for (var i = 0; i < N; i++) { Drop(_marks[i]); _rows[i].Root.Show(false); _rows[i].Shown = null; _rows[i].Said = int.MinValue; _rows[i].Kind = -1; } }
        static void Drop(Mark m) { m.Body = null; m.Shown = null; m.Metres = -1; m.Root.Show(false); }

        public override void Tick(float dt)
        {
            var all = HudState.Mates; var n = HudState.Zombies ? Mathf.Min(N, all.Count) : 0; for (var i = 0; i < N; i++)
            {
                var r = _rows[i]; var m = _marks[i]; r.Root.Show(i < n); if (i >= n) { if (m.Body || m.Shown != null) Drop(m); continue; } var a = all[i]; if (!ReferenceEquals(r.Shown, a.Name)) { r.Shown = a.Name; r.Name.text = Together.Name(a.Name); }
                var kind = a.Out ? 3 : !a.Down ? 0 : a.Alone ? 1 : 2; var said = kind is 0 or 3 ? a.Points : Mathf.CeilToInt(a.Left); if (kind != r.Kind || said != r.Said) { r.Kind = kind; r.Said = said; if (kind == 0) r.Right.SetText("{0}", said); else if (kind == 3) r.Right.text = "Out"; else r.Right.SetText(kind == 1 ? "Up in {0}" : "Down {0}", said); }
                var down = a.Down && !a.Out; r.Post.enabled = !down; r.Post.color = a.Out ? Style.Faint : Style.Friend; r.Back.enabled = r.Ring.enabled = down; r.Name.color = a.Out ? Style.Faint : Style.Paper; r.Right.color = a.Out ? Style.Faint : kind == 2 ? a.Lifted > 0 ? Style.Gain : Style.Foe : Style.Bone; if (down) Fill(r.Ring, a);
                m.Down = down && !a.Alone; var there = a.Body && !a.Out; if (!there) { Drop(m); continue; } m.Body = a.Body; m.Root.Show(true); m.Plate.Show(m.Down); if (!ReferenceEquals(m.Shown, a.Name)) { m.Shown = a.Name; m.Name.text = Together.Name(a.Name); } if (m.Down) Fill(m.Ring, a);
            }
        }
        /// <summary>The seconds that are left run out; as soon as somebody helps, the ring closes instead.</summary>
        static void Fill(Shape ring, in HudState.Mate a) { ring.color = a.Lifted > 0 ? Style.Gain : a.Alone ? Style.Bone : Style.Foe; ring.Length = Mathf.PI * 2 * Mathf.Clamp01(a.Lifted > 0 ? a.Lifted : a.Left / Mathf.Max(0.1f, a.Full)); }

        public override void Track(Camera cam, Vector2 screen)
        {
            foreach (var m in _marks)
            {
                if (!m.Body || !m.Root.gameObject.activeSelf) continue; var at = m.Down ? m.Body.transform.position + Vector3.up * 0.9f : m.Body.EyePosition + Vector3.up * 0.42f; var p = ObjectiveMarkers.OnScreen(cam, screen, at, out var off); m.Root.anchoredPosition = p; var near = Mathf.Clamp01((p.magnitude - 40) / 90);
                if (!m.Down) { m.Fade.Alpha(off ? 0 : 0.85f * near * (1 - 0.8f * HudState.AdsProgress)); m.Name.rectTransform.anchoredPosition = Vector2.zero; continue; }
                m.Name.rectTransform.anchoredPosition = new Vector2(0, 40); m.Turn.Show(off); if (off) m.Turn.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg); var d = Mathf.RoundToInt(Vector3.Distance(cam.transform.position, at)); if (d != m.Metres) { m.Metres = d; m.Dist.SetText("{0} m", d); }
                // Whoever kneels beside them reads the prompt, not this.
                m.Fade.Alpha(off ? 0.95f : Mathf.Lerp(0.3f, 1f, near) * (d < 3 ? 0.35f : 1f));
            }
        }
    }
}
