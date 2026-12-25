using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The answer to a good shot, beside the crosshair where the eye already is: one word for the best thing about it and the points under it. To the side and just above the horizon, where nobody's head reaches on level ground: never on the target, nor on the next man. What follows counts on in the same place. Multiplayer only: Zombies counts points in its own corner.</summary>
    public class ScorePops : HudPart
    {
        /// <summary>From the middle of the screen, in screen heights: beside the crosshair, or beside the round body of a sight that is held to the eye.</summary>
        public const float Near = 0.122f, Aimed = 0.196f, Above = 0.030f;
        const float Lead = 0.05f, Hold = 1.15f, Gone = 0.18f;
        /// <summary>The word lands, its sound plays and the pad answers (ImpactTuning.MedalDelay) in the same moment.</summary>
        const float Beat = 0.2f; const float Chain = 4.5f; // as long as kills add up to a multikill
        readonly TextMeshProUGUI _word, _points; readonly RectTransform _root; readonly CanvasGroup _fade; readonly Dictionary<string, (int n, float at)> _runs = new();
        MedalEvent _best; string _why; bool _new, _head, _kill, _landed = true, _more; int _gain, _sum, _run; float _born = -99, _punch = -99, _killAt = -99, _heard = -99, _shown, _x; Color _tone;
        /// <summary>Medals earned this match, for the end screen: id, title, count. EndScreen.Watch empties it when a new match appears.</summary>
        public static readonly List<(string id, string title, int count)> Earned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Earned.Clear();

        public ScorePops(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Rewards", Ui.Center, Vector2.zero, new Vector2(260, 62), Ui.BottomLeft); _fade = _root.Fader(); _fade.alpha = 0;
            _word = Ui.Text(_root, "Word", "", 38, Style.Paper, Face.Display, TextAlignmentOptions.CaplineLeft, true); _word.Contour().Place(Ui.BottomLeft, new Vector2(0, 46), new Vector2(260, 34), Ui.Left); _points = Ui.Text(_root, "Points", "", 28, Style.Paper, Face.Numerals, TextAlignmentOptions.CaplineLeft, true); _points.Contour(0.46f).Place(Ui.BottomLeft, new Vector2(0, 12), new Vector2(200, 26), Ui.Left);
        }
        public override void Listen() { GameEvents.ScoreAwarded += OnScore; GameEvents.MedalEarned += OnMedal; GameEvents.ActorKilled += OnKill; }
        public override void Unlisten() { GameEvents.ScoreAwarded -= OnScore; GameEvents.MedalEarned -= OnMedal; GameEvents.ActorKilled -= OnKill; }
        public override void Clear() { _runs.Clear(); _best = default; _new = false; _landed = true; _born = _punch = _killAt = _heard = -99; _sum = _run = 0; _shown = 0; _fade.alpha = 0; }

        void Add(int points) { if (!_new) { _new = true; _best = default; _why = null; _head = _kill = false; _gain = 0; } _gain += points; }
        void OnKill(KillInfo k) { if (HudState.Zombies || !k.Killer || k.Killer != Local.Actor || k.Killer == k.Victim) return; Add(0); _kill = true; _head |= k.Headshot && k.Final.Type == DamageType.Bullet; }
        void OnScore(ScoreEvent e) { if (HudState.Zombies || !e.Actor || e.Actor != Local.Actor || e.Points == 0) return; Add(e.Points); if (Ui.Id(e.Reason) != "kill") _why = e.Reason; }
        void OnMedal(MedalEvent e)
        {
            if (!e.Actor || e.Actor != Local.Actor) return; var i = Earned.FindIndex(x => x.id == e.Id); if (i < 0) Earned.Add((e.Id, e.Title, 1)); else Earned[i] = (e.Id, e.Title, Earned[i].count + 1); if (HudState.Zombies || e.Id == null) return;
            Add(e.Points); _runs[e.Id] = _runs.TryGetValue(e.Id, out var r) && Time.time - r.at < Chain ? (r.n + 1, Time.time) : (1, Time.time); if (_best.Id == null || Worth(e) > Worth(_best)) _best = e;
        }
        /// <summary>One word at a time, the most valuable one. A headshot stands above the way it was shot (quickscope and wallbang 75), below what is rarer (no-scope, triple kill, 100 and up).</summary>
        static int Worth(in MedalEvent e) => e.Id == "headshot" ? 80 : e.Points;

        /// <summary>Everything a shot earned arrives within one frame; this puts it up. Points add up as long as kills add up to a multikill, even when the word has gone in between.</summary>
        void Say()
        {
            _new = false; if (_gain == 0 && _best.Id == null) return; var now = Time.time; _more = now - _punch < Hold; if (_more || _kill && now - _killAt < Chain) _sum += _gain; else { _sum = _gain; _shown = 0; } if (_kill) _killAt = now; _punch = now; if (!_more) { _born = now; _x = HudState.AdsProgress > 0.5f && !(HudState.Weapon && HudState.Weapon.IsSniper) ? Aimed : Near; }
            var medal = _best.Id != null; var n = medal ? _runs[_best.Id].n : 0; _word.text = medal ? n > 1 ? $"{Ui.Voice(_best.Title)} ×{n}" : Ui.Voice(_best.Title) : Ui.Voice(_why) ?? ""; _tone = _head ? Style.Gold : Style.Paper; _landed = !medal;
        }
        public override void Tick(float dt)
        {
            if (_new) Say(); var now = Time.time; var up = now - _punch; if (up > Hold + Gone || HudState.Zombies) { if (_fade.alpha > 0) _fade.alpha = 0; return; }
            // Comes out from the crosshair, a little too large and white hot, and is in its place on the beat. When it is up already only the change is struck.
            var t = now - _born - Lead; _fade.Alpha(Ease.Ramp(t, 0, 0.05f) * (1 - Ease.Ramp(up, Hold, Hold + Gone))); var k = 1 - Ease.Out(t / (Beat - Lead)); var hit = 1 - Ease.Out((up - (_more ? 0 : Lead)) / 0.13f); var s = 1 + 0.24f * hit;
            _root.anchoredPosition = new Vector2(_x * _screen.y - 26 * k, Above * _screen.y); _word.rectTransform.localScale = new Vector3(s, s, 1); var c = Color.Lerp(Color.white, _tone, Ease.Ramp(up, 0.09f, 0.24f)); if (_word.color != c) _word.color = c;
            if (_shown != _sum) { _shown = Mathf.MoveTowards(_shown, _sum, dt * Mathf.Max(600, Mathf.Abs(_sum) / 0.16f)); if (_shown >= 0) _points.SetText("+{0}", Mathf.RoundToInt(_shown)); else _points.SetText("{0}", Mathf.RoundToInt(_shown)); }
            if (!_landed && up >= Beat) { _landed = true; _run = now - _heard < Chain ? Mathf.Min(_run + 1, 4) : 0; _heard = now; Services.Audio.Play2D(Cues.Medal, 1, 1 + 0.05f * _run); }
        }
        Vector2 _screen = new(1728, 1080); public override void Track(Camera cam, Vector2 screen) => _screen = screen;

        /// <summary>The badge for a medal id, forgiving about spelling.</summary>
        public static Sprite Art(string id)
        {
            var k = Ui.Id(id); var s = IconSet.Get("medal_" + k); if (s) return s;
            foreach (var (from, to) in Alias) if (k.Contains(from)) return IconSet.Get("medal_" + to);
            var n = 0; foreach (var c in k) if (char.IsDigit(c)) n = n * 10 + c - '0'; if (n >= 2 && n <= 8 && (k.Contains("kill") || k.Contains("multi"))) return IconSet.Get("medal_multi" + n);
            return IconSet.Get("medal_special");
        }
        static readonly (string, string)[] Alias = { ("quick", "quickscope"), ("noscope", "noscope"), ("360", "spin360"), ("collat", "collateral"), ("long", "longshot"), ("point", "pointblank"), ("wall", "wallbang"), ("air", "airborne"), ("jump", "airborne"), ("slide", "slidekill"), ("reveng", "revenge"), ("payback", "revenge"), ("buzz", "buzzkill"), ("first", "firstblood"), ("double", "multi2"), ("triple", "multi3"), ("quad", "multi4"), ("knife", "melee"), ("melee", "melee"), ("grenade", "explosive"), ("frag", "explosive"), ("captur", "capture"), ("defen", "defend"), ("head", "headshot") };
    }
}
