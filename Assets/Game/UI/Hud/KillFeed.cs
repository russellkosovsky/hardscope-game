using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Top right, newest at the top, four at most. Your own lines stay longer and end in an amber post.</summary>
    public class KillFeed : HudPart
    {
        class Row { public RectTransform Root; public CanvasGroup Fade; public Shape Plate, Post; public TextMeshProUGUI Killer, Victim; public Image Weapon, Head; public float Born = -99, Life, Y; }
        const int N = 4; const float H = 34; readonly Row[] _rows = new Row[N]; readonly RectTransform _root; int _next;
        public KillFeed(RectTransform parent)
        {
            _root = Ui.Rect(parent, "KillFeed", Ui.TopRight, new Vector2(-Style.Margin, -Style.Margin), new Vector2(560, 140));
            for (var i = 0; i < N; i++)
            {
                var r = new Row { Root = Ui.Rect(_root, "Row", Ui.TopRight, Vector2.zero, new Vector2(300, H - 4)) }; r.Fade = r.Root.Fader(); r.Fade.alpha = 0; r.Plate = Ui.Box(r.Root, "Plate", Style.Ink.A(0.55f), 3, 0, Color.clear); r.Plate.Fill(); r.Post = Ui.Line(r.Root, "Post", Style.Amber); r.Post.Place(Ui.Right, Vector2.zero, new Vector2(3, H - 4));
                r.Killer = Ui.Text(r.Root, "Killer", "", 20, Color.white, Face.Text, TextAlignmentOptions.CaplineLeft, true); r.Victim = Ui.Text(r.Root, "Victim", "", 20, Color.white, Face.Text, TextAlignmentOptions.CaplineLeft, true); r.Weapon = Ui.Icon(r.Root, "Weapon", null, Style.Paper); r.Head = Ui.Icon(r.Root, "Head", "headshot", Style.Gold); _rows[i] = r; r.Root.Show(false);
            }
        }
        public override void Listen() => GameEvents.ActorKilled += OnKill;
        public override void Unlisten() => GameEvents.ActorKilled -= OnKill;
        public override void Clear() { foreach (var r in _rows) { r.Born = -99; r.Root.Show(false); } }
        void OnKill(KillInfo k)
        {
            if (HudState.Zombies || !k.Victim) return; var me = Local.Actor; var r = _rows[_next]; _next = (_next + 1) % N; var mine = me && (k.Killer == me || k.Victim == me); r.Born = Time.time; r.Life = mine ? 6 : 4; r.Y = -H * 0.6f;
            var self = !k.Killer || k.Killer == k.Victim; var x = 12f;
            r.Killer.enabled = !self; if (!self) { r.Killer.text = k.Assister && k.Killer ? $"{Together.Name(k.Killer.DisplayName)} + {Together.Name(k.Assister.DisplayName)}" : Together.Name(k.Killer.DisplayName); r.Killer.color = Style.Of(k.Killer); var w = r.Killer.GetPreferredValues().x; r.Killer.Place(Ui.Left, new Vector2(x, 0), new Vector2(w, 24)); x += w + 12; }
            var gun = k.Final.Weapon; var icon = Ui.WeaponIcon(gun); var wide = gun && gun.icon && k.Final.Type == DamageType.Bullet; if (!wide && !(icon && !gun.icon)) { icon = IconSet.Get(k.Final.Type switch { DamageType.Melee => "knife", DamageType.Explosion => "explosion", DamageType.Fire => "fire", DamageType.Bullet => null, _ => "death" }) ?? (k.Final.Type == DamageType.Bullet ? null : IconSet.Get("death")); }
            r.Weapon.SetSprite(icon); r.Weapon.color = Style.Paper; if (icon) { var iw = wide ? 88f : 24f; r.Weapon.Place(Ui.Left, new Vector2(x, 0), new Vector2(iw, 24)); x += iw + 10; } else if (!self) { r.Head.Place(Ui.Left, Vector2.zero, Vector2.zero); }
            r.Head.enabled = k.Headshot && k.Final.Type == DamageType.Bullet; if (r.Head.enabled) { r.Head.Place(Ui.Left, new Vector2(x - 2, 0), new Vector2(24, 24)); x += 32; }
            r.Victim.text = Together.Name(k.Victim.DisplayName); r.Victim.color = Style.Of(k.Victim); var vw = r.Victim.GetPreferredValues().x; r.Victim.Place(Ui.Left, new Vector2(x, 0), new Vector2(vw, 24)); x += vw + 12;
            r.Root.sizeDelta = new Vector2(x, H - 4); r.Plate.color = Style.Ink.A(0.86f); r.Post.enabled = mine; r.Root.Show(true);
        }
        public override void Tick(float dt)
        {
            for (var i = 0; i < N; i++)
            {
                var r = _rows[(_next - 1 - i + N * 2) % N]; var age = Time.time - r.Born; if (age > r.Life + 0.3f) { r.Root.Show(false); continue; }
                r.Y = Smooth.Damp(r.Y, -i * H, 0.035f, dt); r.Root.anchoredPosition = new Vector2(28 * (1 - Ease.Out(age / 0.13f)), Mathf.Abs(r.Y + i * H) < 0.2f ? -i * H : r.Y); r.Fade.Alpha(Ease.Ramp(age, 0, 0.08f) * (1 - Ease.Ramp(age, r.Life, r.Life + 0.3f)));
            }
        }
    }
}
