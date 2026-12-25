using UnityEngine;
using static Hardscope.PadUi;

namespace Hardscope
{
    public enum Lesson { Look, Precise, Flick, Edge, Aim, Press, Fire, Track, Quickscope, SlideShot, Choose }
    public enum HandDevice { Pad, Mouse, Gamepad }

    /// <summary>Moving pictures of the right hand for each skill: a pad (or mouse) seen from above and, beside it, what the view does in return.</summary>
    public static class PadLesson
    {
        public static float Length(Lesson l) => l switch { Lesson.Look => 3.2f, Lesson.Precise => 3.4f, Lesson.Flick => 2.4f, Lesson.Edge => 3f, Lesson.Aim => 2.8f, Lesson.Fire or Lesson.Press => 2.4f, Lesson.Track => 3.4f, Lesson.Quickscope => 2.6f, Lesson.SlideShot => 3f, _ => 3f };

        /// <summary>What the hand is doing at a moment. Positions are shares of the pad, x right and y up.</summary>
        struct Pose { public Vector2 A, B; public float Down, Second, Press, Trail, Turn, Scope, Glide; public Vector2 From; public bool Man; public float ManX; }

        static Pose At(Lesson l, float t)
        {
            var p = new Pose { A = new Vector2(0.45f, 0.5f), Down = 1 }; p.B = Vector2.zero;
            switch (l)
            {
                case Lesson.Look: p.A.x = 0.45f + 0.22f * Mathf.Sin(t / 3.2f * Mathf.PI * 2); p.A.y = 0.52f + 0.06f * Mathf.Sin(t / 1.6f * Mathf.PI * 2); p.Turn = p.A.x - 0.45f; break;
                case Lesson.Precise: p.A.x = 0.42f + 0.07f * Ramp(t, 0.4f, 2.4f) - 0.07f * Ramp(t, 2.9f, 3.3f); p.Turn = (p.A.x - 0.49f) * 1.6f; p.Man = true; p.ManX = 0; break;
                case Lesson.Flick:
                    p.From = new Vector2(0.2f, 0.45f); p.A = new Vector2(Mathf.Lerp(0.2f, 0.82f, Mathf.Pow(Mathf.Clamp01((t - 0.5f) / 0.24f), 1.4f)), 0.5f); p.Down = Ramp(t, 0.1f, 0.25f) * (1 - Ramp(t, 0.72f, 0.8f)); p.Trail = Hold(t, 0.52f, 0.8f, 0.3f); p.Turn = 0.8f * Ramp(t, 0.5f, 0.74f) + 0.7f * (1 - Mathf.Pow(1 - Mathf.Clamp01((t - 0.74f) / 0.8f), 3)); break;
                case Lesson.Edge: p.From = new Vector2(0.5f, 0.5f); p.A = new Vector2(Mathf.Lerp(0.5f, 0.965f, Ramp(t, 0.3f, 0.75f)), 0.5f); p.Trail = Hold(t, 0.35f, 0.75f, 0.25f); p.Glide = Hold(t, 0.8f, 2.4f, 0.15f); p.Down = 1 - Ramp(t, 2.5f, 2.6f); p.Turn = 0.25f * Ramp(t, 0.3f, 0.75f) + Mathf.Clamp(t - 0.75f, 0, 1.75f) * 0.55f; break;
                case Lesson.Aim: p.Second = Hold(t, 0.7f, 2f, 0.08f); p.Scope = Hold(t, 0.72f, 2.02f, 0.2f); break;
                case Lesson.Fire: case Lesson.Press: p.Second = Hold(t, 0.4f, 1.9f, 0.08f); p.Scope = Hold(t, 0.42f, 1.92f, 0.2f); p.Press = Hold(t, 1.05f, 1.3f, 0.05f); p.Man = true; break;
                case Lesson.Track: p.A.x = 0.36f + 0.22f * Ramp(t, 0.5f, 2.9f); p.Second = Hold(t, 0.35f, 3f, 0.08f); p.Scope = 0.35f * Hold(t, 0.4f, 3f, 0.2f); p.Press = Hold(t, 0.7f, 2.9f, 0.05f); p.Turn = (p.A.x - 0.36f) * 1.2f; p.Man = true; p.ManX = p.Turn + 0.02f * Mathf.Sin(t * 9); break;
                case Lesson.Quickscope: Quick(ref p, t, 0.4f); break;
                case Lesson.SlideShot: Quick(ref p, t, 1.0f); break;
                case Lesson.Choose: p.A.x = 0.5f + 0.33f * Mathf.Sin(t / 3f * Mathf.PI * 2); break;
            }
            p.B = p.A + new Vector2(0.15f, 0.045f); return p;
        }
        static void Quick(ref Pose p, float t, float at)
        {
            p.From = new Vector2(0.28f, 0.48f); p.A = new Vector2(Mathf.Lerp(0.28f, 0.5f, Ramp(t, at, at + 0.22f)), 0.5f); p.Trail = Hold(t, at, at + 0.2f, 0.25f); p.Second = Hold(t, at + 0.16f, at + 0.62f, 0.05f); p.Scope = Hold(t, at + 0.18f, at + 0.66f, 0.14f); p.Press = Hold(t, at + 0.4f, at + 0.52f, 0.04f);
            p.Turn = 0.55f * Ramp(t, at, at + 0.22f); p.Man = true; p.ManX = 0.55f;
        }

        /// <summary>follow: where the real finger is, in shares of the pad, for the lesson that asks a question. Its picture must show the answer given, not a film.</summary>
        public static void Draw(PadPen pen, Vector2 size, Lesson lesson, HandDevice device, float time, float padAspect = 156f / 96f, Vector2? follow = null)
        {
            var t = Mathf.Repeat(time, Length(lesson)); var p = At(lesson, t); if (follow is { } real) p.A = new Vector2(Mathf.Clamp(real.x, 0.05f, 0.95f), Mathf.Clamp(real.y, 0.1f, 0.9f)); var half = size.x * 0.5f - 8; var h = Mathf.Min(size.y, half / padAspect); var pad = new Vector2(h * padAspect, h);
            var left = new Vector2(half * 0.5f, size.y * 0.5f); if (device == HandDevice.Pad) Pad(pen, left, pad, p, lesson); else if (device == HandDevice.Mouse) Mouse(pen, left, h, p, lesson); else Stick(pen, left, h, p);
            Screen(pen, new Vector2(size.x - half * 0.5f, size.y * 0.5f), pad, p, t, lesson);
        }

        static void Pad(PadPen pen, Vector2 centre, Vector2 size, in Pose p, Lesson lesson)
        {
            var u = size.y / 100f; pen.Box(centre, size, 7 * u, PadPen.Glass, 1.3f * u, PadPen.Fade(PadPen.Paper, 0.45f)); Vector2 On(Vector2 s) => centre + new Vector2((s.x - 0.5f) * size.x, (s.y - 0.5f) * size.y);
            if (lesson == Lesson.Edge) { var w = size.x * 0.05f; pen.Box(On(new Vector2(0.972f, 0.5f)), new Vector2(w, size.y * 0.86f), w * 0.4f, PadPen.Fade(PadPen.Amber, 0.14f + 0.3f * p.Glide)); }
            if (lesson == Lesson.Choose) for (var i = 1; i < 3; i++) pen.Line(On(new Vector2(i / 3f, 0.12f)), On(new Vector2(i / 3f, 0.88f)), 1 * u, PadPen.Fade(PadPen.Paper, 0.25f));
            if (p.Trail > 0.01f) pen.Line(On(p.From), On(p.A), 11 * u, PadPen.Fade(PadPen.Amber, 0), PadPen.Fade(PadPen.Amber, 0.55f * p.Trail));
            Finger(pen, On(p.A), u, p.Down, p.Press); if (lesson is Lesson.Aim or Lesson.Fire or Lesson.Press or Lesson.Track or Lesson.Quickscope or Lesson.SlideShot) Finger(pen, On(p.B), u, p.Second, 0);
        }
        /// <summary>A finger from above, reaching in from the near side, where it dissolves. Off the pad it floats as an outline; on it, it is solid; pressing sends a ring out.</summary>
        static void Finger(PadPen pen, Vector2 tip, float u, float down, float press)
        {
            var lift = new Vector2(2, 6) * (u * (1 - down)); var width = 13 * u; var reach = 62 * u; const float lean = 9; var along = (Vector2)(Quaternion.Euler(0, 0, lean) * Vector3.up); var at = tip + lift; var body = at - along * (reach * 0.5f - width * 0.5f);
            if (press > 0) pen.Disc(tip, (11 + 9 * press) * u, PadPen.Fade(PadPen.Amber, 0.35f * press), 1.8f * u, PadPen.Fade(PadPen.Amber, press)); else if (down > 0.5f) pen.Disc(tip, 11f * u, Color.clear, 1.1f * u, PadPen.Fade(PadPen.Paper, 0.3f * down));
            pen.Dissolving(at, at - along * (reach - width * 0.5f)).Box(body, new Vector2(width, reach), width * 0.5f, PadPen.Fade(PadPen.Paper, Mathf.Lerp(0.1f, 0.95f, down)), 1.1f * u, PadPen.Fade(PadPen.Paper, 0.7f), lean); pen.Box(at + along * 1.2f * u, new Vector2(8.4f, 9f) * u, 3.6f * u, PadPen.Fade(PadPen.Ink, 0.16f * down), 0, default, lean);
            pen.Line(at - along * 15.5f * u - Perp(along) * 3.2f * u, at - along * 15.5f * u + Perp(along) * 3.2f * u, 0.8f * u, PadPen.Fade(PadPen.Ink, 0.3f * down));
        }
        static Vector2 Perp(Vector2 v) => new(v.y, -v.x);

        static void Mouse(PadPen pen, Vector2 centre, float h, in Pose p, Lesson lesson)
        {
            var u = h / 100f; var at = centre + new Vector2((p.A.x - 0.45f) * h * 1.1f, 0); var body = new Vector2(46, 78) * u; if (p.Trail > 0.01f) pen.Line(centre + new Vector2((p.From.x - 0.45f) * h * 1.1f, 0), at, 20 * u, PadPen.Fade(PadPen.Amber, 0), PadPen.Fade(PadPen.Amber, 0.4f * p.Trail));
            pen.Box(at, body, 22 * u, PadPen.Glass, 1.4f * u, PadPen.Fade(PadPen.Paper, 0.75f)); var button = new Vector2(18.5f, 28) * u; var y = body.y * 0.5f - 18 * u;
            pen.Box(at + new Vector2(-11 * u, y), button, 8 * u, PadPen.Fade(PadPen.Amber, p.Press), 1 * u, PadPen.Fade(PadPen.Paper, 0.4f)); pen.Box(at + new Vector2(11 * u, y), button, 8 * u, PadPen.Fade(PadPen.Paper, 0.9f * p.Second), 1 * u, PadPen.Fade(PadPen.Paper, 0.4f)); pen.Box(at + new Vector2(0, y + 2 * u), new Vector2(3.6f, 11) * u, 1.8f * u, PadPen.Paper);
        }
        static void Stick(PadPen pen, Vector2 centre, float h, in Pose p)
        {
            var u = h / 100f; pen.Disc(centre, 30 * u, PadPen.Glass, 1.4f * u, PadPen.Fade(PadPen.Paper, 0.6f)); pen.Disc(centre + new Vector2(Mathf.Clamp((p.A.x - 0.45f) * 60, -14, 14), 0) * u, 17 * u, PadPen.Fade(PadPen.Paper, 0.9f));
            pen.Box(centre + new Vector2(-24, 44) * u, new Vector2(34, 11) * u, 4 * u, PadPen.Fade(PadPen.Paper, 0.9f * p.Second), 1 * u, PadPen.Fade(PadPen.Paper, 0.6f)); pen.Box(centre + new Vector2(24, 44) * u, new Vector2(34, 11) * u, 4 * u, PadPen.Fade(PadPen.Amber, p.Press), 1 * u, PadPen.Fade(PadPen.Paper, 0.6f));
        }

        /// <summary>The view: a horizon with posts that slides as the hand turns it, a man, a crosshair or a scope.</summary>
        static void Screen(PadPen pen, Vector2 centre, Vector2 size, in Pose p, float t, Lesson lesson)
        {
            var u = size.y / 100f; var w = size.x; pen.Box(centre, size, 3 * u, PadPen.Fade(PadPen.Ink, 0.75f), 1.3f * u, PadPen.Fade(PadPen.Paper, 0.45f)); var lift = 0f; var roll = 0f; if (lesson == Lesson.SlideShot) { lift = 16 * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.75f) / 0.95f)) - 9 * Hold(t, 0.1f, 0.65f, 0.12f); roll = 0; }
            if (lesson == Lesson.Choose) { Pace(pen, centre, u, p.A.x); return; } var ground = -12 * u - lift * u * (1 - 0.7f * p.Scope); var zoom = 1 + 1.3f * p.Scope; var edge = w * 0.5f - 2 * u; pen.Line(centre + new Vector2(-edge, ground * zoom), centre + new Vector2(edge, ground * zoom), 1.1f * u, PadPen.Fade(PadPen.Steel, 0.7f));
            for (var i = -9; i <= 14; i++) { var x = (i * 0.24f - p.Turn) * w * zoom; if (Mathf.Abs(x) > edge) continue; var tall = (i % 3 == 0 ? 15 : 7) * u * zoom; pen.Line(centre + new Vector2(x, ground * zoom), centre + new Vector2(x, Mathf.Min(ground * zoom + tall, size.y * 0.46f)), 1.4f * u, PadPen.Fade(PadPen.Steel, 0.45f)); }
            if (p.Man)
            {
                var x = (p.ManX - p.Turn) * w * zoom; var hit = p.Press > 0.2f && Mathf.Abs(x) < 9 * u; var c = hit ? PadPen.Amber : PadPen.Paper; var s = u * zoom * 0.85f;
                if (Mathf.Abs(x) < edge - 8 * s) { var foot = centre + new Vector2(x, ground * zoom); pen.Box(foot + new Vector2(0, 11 * s), new Vector2(12, 20) * s, 4.5f * s, c); pen.Disc(foot + new Vector2(0, 26 * s), 4.6f * s, c); }
            }
            if (p.Glide > 0.01f) pen.Arrow(centre + new Vector2(w * 0.1f, 30 * u), centre + new Vector2(w * 0.36f, 30 * u), 2.2f * u, PadPen.Fade(PadPen.Amber, p.Glide));
            if (p.Scope > 0.5f) { var a = (p.Scope - 0.5f) * 2; var r = 36 * u; pen.Disc(centre, r, Color.clear, 2.4f * u, PadPen.Fade(PadPen.Paper, a)); pen.Line(centre - new Vector2(r, 0), centre + new Vector2(r, 0), 0.8f * u, PadPen.Fade(PadPen.Paper, a)); pen.Line(centre - new Vector2(0, r), centre + new Vector2(0, r), 0.8f * u, PadPen.Fade(PadPen.Paper, a)); }
            else { var g = 5 * u * (1 - p.Scope); foreach (var d in PadPen.Cross) pen.Line(centre + d * (g + 1 * u), centre + d * (g + 6 * u), 1.3f * u, PadPen.Paper); }
        }
    
        /// <summary>Slower, just right, faster: one to three chevrons, the chosen one lit.</summary>
        static void Pace(PadPen pen, Vector2 centre, float u, float x)
        {
            var pick = Mathf.Clamp((int)(x * 3), 0, 2); for (var i = 0; i < 3; i++) { var c = PadPen.Fade(i == pick ? PadPen.Amber : PadPen.Paper, i == pick ? 1 : 0.35f); for (var k = 0; k <= i; k++) { var at = centre + new Vector2((i - 1) * 48 + (k - i * 0.5f) * 11, 0) * u; pen.Line(at + new Vector2(-4, 10) * u, at + new Vector2(4, 0) * u, 3 * u, c); pen.Line(at + new Vector2(4, 0) * u, at + new Vector2(-4, -10) * u, 3 * u, c); } }
        }
    }
}
