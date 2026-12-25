using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    /// <summary>Blood and darkness at the edges as health drops, a flush on each hit, and the flashbang white-out.</summary>
    public class HurtOverlay : HudPart
    {
        static readonly int Level = Shader.PropertyToID("_Level"), Dark = Shader.PropertyToID("_Dark"), Hit = Shader.PropertyToID("_Hit"), Gore = Shader.PropertyToID("_Gore"), Tint = Shader.PropertyToID("_Tint");
        readonly RawImage _img; readonly Material _m; readonly Image _flash; float _level, _dark, _hit, _down, _flashA, _dead; float _sentL = -1, _sentD = -1, _sentH = -1;
        public HurtOverlay(RectTransform parent) { _m = new Material(UiTheme.I.hurt); _img = Ui.Add<RawImage>(parent, "Hurt", Color.white); _img.texture = UiTheme.I.blood; _img.material = _m; _img.Fill(); _img.enabled = false; _flash = Ui.Add<Image>(parent, "Flash", new Color(1, 0.995f, 0.97f, 0)); _flash.Fill(); _flash.enabled = false; }
        public override void Listen() => GameEvents.ActorDamaged += OnDamage;
        public override void Unlisten() => GameEvents.ActorDamaged -= OnDamage;
        void OnDamage(DamageEvent e) { if (e.Victim && e.Victim == Local.Actor) _hit = Mathf.Max(_hit, Mathf.Clamp01(0.45f + e.Info.Amount / 90f)); }
        public override void Clear() { _level = _dark = _hit = _down = _dead = 0; }
        public override void Tick(float dt)
        {
            var h = HudState.MaxHealth > 0 ? Mathf.Clamp01(HudState.Health / HudState.MaxHealth) : 1; var downed = HudState.DownedLeft > 0; _dead = HudState.Alive || downed ? 0 : _dead + dt; var lost = _dead <= 0 ? Mathf.Clamp01((0.82f - h) / 0.82f) : 0.8f * (1 - Ease.Ramp(_dead, 0.3f, 0.7f)); // your own blood is out of the way when the kill cam starts
            if (downed) lost = Mathf.Max(lost, 0.7f);
            var beat = lost > 0.6f ? 0.5f + 0.5f * Mathf.Sin(Time.time * 7.4f) : 0; var up = lost > _level; _level = Smooth.Damp(_level, lost, up ? 0.03f : 0.22f, dt); _dark = Smooth.Damp(_dark, lost * 0.62f + beat * 0.10f * lost, up ? 0.04f : 0.25f, dt); _hit = Mathf.MoveTowards(_hit, 0, dt / 0.32f); _down = Mathf.MoveTowards(_down, downed ? 1 : 0, dt / 0.3f);
            var on = _level > 0.01f || _hit > 0.01f || _dark > 0.01f; _img.enabled = on;
            if (on) { var l = _level * 0.58f; if (Mathf.Abs(l - _sentL) > 0.002f) _m.SetFloat(Level, _sentL = l); if (Mathf.Abs(_dark - _sentD) > 0.002f) _m.SetFloat(Dark, _sentD = _dark); if (_hit != _sentH) _m.SetFloat(Hit, _sentH = _hit); _m.SetFloat(Gore, GameSettings.Data.bloodAndGore ? 1 : 0); _m.SetFloat(Tint, _down); }
            if (HudState.FlashAmount != _flashA) { _flashA = HudState.FlashAmount; var veil = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1f, _flashA)); _flash.enabled = veil > 0.004f; _flash.Alpha(veil); /* the rest is overexposure, see ScreenState */ }
        }
    }
}
