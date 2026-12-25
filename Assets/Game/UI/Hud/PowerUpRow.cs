using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Running power-ups, bottom centre, each inside a ring that burns down. Blinks in the last seconds.</summary>
    public class PowerUpRow : HudPart
    {
        class Item { public RectTransform Root; public CanvasGroup Fade; public Medal Badge; public Shape Ring; public TextMeshProUGUI Title; public string Id; public float Born; }
        const int N = 4; readonly Item[] _items = new Item[N]; readonly RectTransform _root;
        public PowerUpRow(RectTransform parent)
        {
            _root = Ui.Rect(parent, "PowerUps", Ui.Bottom, new Vector2(0, 44), new Vector2(600, 110)); for (var i = 0; i < N; i++)
            {
                var it = new Item { Root = Ui.Rect(_root, "PowerUp", Ui.Bottom, Vector2.zero, new Vector2(100, 104), Ui.Bottom) }; it.Fade = it.Root.Fader(); it.Badge = Ui.Add<Medal>(it.Root, "Badge", Color.white); it.Badge.Place(Ui.Bottom, new Vector2(0, 66), new Vector2(68, 68), Ui.Center); var back = Ui.Ring(it.Root, "Back", Style.Ink.A(0.6f), 6); back.Place(Ui.Bottom, new Vector2(0, 66), new Vector2(84, 84), Ui.Center); it.Ring = Ui.Ring(it.Root, "Left", Style.Bone, 4); it.Ring.Place(Ui.Bottom, new Vector2(0, 66), new Vector2(82, 82), Ui.Center);
                it.Title = Ui.Text(it.Root, "Title", "", 18, Style.Bone, Face.Text, TextAlignmentOptions.Capline, true); it.Title.Place(Ui.Bottom, new Vector2(0, 4), new Vector2(120, 18)); it.Root.Show(false); _items[i] = it;
            }
        }
        public override void Tick(float dt)
        {
            var on = HudState.Zombies; _root.Show(on); if (!on) return; var p = HudState.PowerUps; var n = Mathf.Min(N, p.Count);
            for (var i = 0; i < N; i++)
            {
                var it = _items[i]; it.Root.Show(i < n); if (i >= n) { it.Id = null; continue; } var u = p[i]; if (it.Id != u.Id) { it.Id = u.Id; it.Badge.Sprite = IconSet.Get("power_" + Ui.Id(u.Id)) ?? IconSet.Get("perk_unknown"); it.Title.text = u.Title; it.Born = Time.time; }
                it.Root.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 118, 0); it.Ring.Length = Mathf.PI * 2 * Mathf.Clamp01(u.Left / Mathf.Max(0.1f, u.Duration)); it.Ring.color = u.Left < 6 ? Style.Blood : Style.Bone; it.Fade.Alpha(u.Left < 6 && Mathf.Repeat(u.Left, u.Left < 3 ? 0.3f : 0.6f) < (u.Left < 3 ? 0.12f : 0.2f) ? 0.35f : 1); var s = Mathf.LerpUnclamped(1.7f, 1, Ease.Back((Time.time - it.Born) / 0.25f)); it.Badge.rectTransform.localScale = new Vector3(s, s, 1);
            }
        }
    }
}
