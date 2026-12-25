using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The middle of the screen: crosshair at the true spread, hitmarkers with their sound, damage arcs, and the name of the friend you are looking at. An enemy has no name here: it would lie on him, the crosshair turns red instead.</summary>
    public class AimPart : HudPart
    {
        readonly Reticle _reticle; readonly DamageArcs _arcs; readonly TextMeshProUGUI _name; string _shownName; HitKind _kind; float _hitAt = -9, _red, _nameA, _lastSound; int _shot = -1; Camera _cam; float _height = 1080, _gap = 12;
        public AimPart(RectTransform parent)
        {
            _arcs = Ui.Add<DamageArcs>(parent, "Damage", Color.white); _arcs.Place(Ui.Center, Vector2.zero, Vector2.zero); _reticle = Ui.Add<Reticle>(parent, "Reticle", Color.white); _reticle.Place(Ui.Center, Vector2.zero, Vector2.zero);
            _name = Ui.Text(parent, "Target", "", 20, Style.Friend, Face.Text, TextAlignmentOptions.Capline, true); _name.Contour(0.46f).Place(Ui.Center, new Vector2(0, -58), new Vector2(400, 24)); _name.Alpha(0);
        }
        public override void Listen() { GameEvents.ActorDamaged += OnDamage; }
        public override void Unlisten() { GameEvents.ActorDamaged -= OnDamage; }
        public override void Clear() { _hitAt = -9; _arcs.Wipe(); }

        void OnDamage(DamageEvent e)
        {
            var me = Local.Actor; if (!me || !HudState.Visible) return;
            if (e.Victim == me)
            {
                if (e.Info.Type == DamageType.Fall) return; var by = e.Info.Attacker; _arcs.Add(by, by && by != me ? by.transform.position : me.transform.position - e.Info.Direction * 5f, e.Info.Amount); return;
            }
            if (e.Info.Attacker != me) return;
            var head = e.Info.Zone == HitZone.Head && e.Info.Type == DamageType.Bullet; var kind = e.Killed ? head ? HitKind.HeadKill : HitKind.Kill : head ? HitKind.Head : HitKind.Body;
            // One marker per trigger pull; a better hit from the same shot upgrades it.
            var same = e.Info.ShotId != 0 && e.Info.ShotId == _shot && Time.time - _hitAt < 0.05f; if (same && kind <= _kind) return; _shot = e.Info.ShotId; _kind = kind; _hitAt = Time.time;
            if (kind < HitKind.Kill && Time.time - _lastSound < 0.03f) return; _lastSound = Time.time;
            Services.Audio.Play2D(kind == HitKind.Body ? Cues.HitMarker : kind == HitKind.Head ? Cues.HitMarkerHead : Cues.HitMarkerKill); if (kind == HitKind.HeadKill) Services.Audio.Play2D(Cues.HitMarkerHead);
        }

        public override void Tick(float dt)
        {
            _red = Mathf.MoveTowards(_red, HudState.TargetIsEnemy ? 1 : 0, dt / 0.06f); var a = HudState.Alive && !HudState.ScopeOverlay && HudState.Weapon ? 1 - Ease.InOut(HudState.AdsProgress / 0.55f) : 0; if (HudState.Weapon && HudState.Weapon.weaponClass == WeaponClass.Melee) a *= 0.6f;
            if (_cam) { var k = _height * 0.5f / Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad); _gap = Mathf.Clamp(Mathf.Tan(HudState.SpreadDegrees * Mathf.Deg2Rad) * k, 3, 260); }
            _reticle.Set(_gap, a, Color.Lerp(Style.Paper, Style.Foe, _red), GameSettings.Data.streamerCrosshair, _kind, Time.time - _hitAt);
            var n = HudState.Alive && !HudState.TargetIsEnemy ? HudState.TargetName : null; if (!string.IsNullOrEmpty(n) && !ReferenceEquals(n, _shownName) && n != _shownName) { _shownName = n; _name.text = Together.Name(n); }
            _nameA = Mathf.MoveTowards(_nameA, string.IsNullOrEmpty(n) ? 0 : 1, dt / 0.12f); _name.Alpha(_nameA);
        }
        public override void Track(Camera cam, Vector2 screen) { _cam = cam; _height = screen.y; _arcs.Track(cam); }
    }
}
