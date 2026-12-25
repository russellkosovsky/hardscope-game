using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hardscope
{
    public class Minimap : HudPart
    {
        const float R = 108f, Metres = Radar.Reach; static readonly int View = Shader.PropertyToID("_View"), Rot = Shader.PropertyToID("_Rot"), World = Shader.PropertyToID("_World"), MapTex = Shader.PropertyToID("_MapTex");
        readonly RectTransform _root; readonly Material _mat; readonly MapBlips _blips; readonly TextMeshProUGUI _north; readonly Dictionary<Actor, float> _fired = new(); readonly TextMeshProUGUI[] _obj = new TextMeshProUGUI[4]; readonly Shape[] _objBack = new Shape[4]; readonly IObjective[] _objSeen = new IObjective[4]; MapInfo _map;

        public Minimap(RectTransform parent)
        {
            _root = Ui.Rect(parent, "Minimap", Ui.TopLeft, new Vector2(Style.Margin, -Style.Margin), new Vector2(R * 2, R * 2)); _mat = new Material(UiTheme.I.map); var img = Ui.Add<RawImage>(_root, "Map", Color.white); img.texture = Texture2D.whiteTexture; img.material = _mat; img.Fill();
            _blips = Ui.Add<MapBlips>(_root, "Blips", Color.white); _blips.Fill(); _blips.Radius = R - 1;
            for (var i = 0; i < 4; i++) { _objBack[i] = Ui.Box(_root, "Flag", Style.Ink.A(0.85f), 4, 1.8f, Style.Paper); _objBack[i].Place(Ui.Center, Vector2.zero, new Vector2(22, 22)); _obj[i] = Ui.Text(_objBack[i].transform, "Id", "", 17, Style.Paper, Face.Display, TextAlignmentOptions.Capline); _obj[i].Fill(); _objBack[i].Show(false); }
            _north = Ui.Text(_root, "N", "N", 19, Style.Amber, Face.Display, TextAlignmentOptions.Capline); _north.Place(Ui.Center, Vector2.zero, new Vector2(24, 24));
        }
        public override void Listen() => GameEvents.ShotFired += OnShot;
        public override void Unlisten() => GameEvents.ShotFired -= OnShot;
        void OnShot(ShotEvent e) { if (Radar.LeavesDot(e)) _fired[e.Shooter] = Time.time; }
        public override void Clear() { _map = null; _mat.SetTexture(MapTex, null); _fired.Clear(); System.Array.Clear(_objSeen, 0, _objSeen.Length); foreach (var o in _objBack) o.Show(false); }
        public override void Tick(float dt) => _root.Show(!HudState.Zombies);

        public override void Track(Camera cam, Vector2 screen)
        {
            if (HudState.Zombies || !_root.gameObject.activeInHierarchy) return; var t = cam.transform; var me = Local.Actor; var at = me ? me.transform.position : t.position; var f = t.forward; var yaw = f.x * f.x + f.z * f.z > 1e-5f ? Mathf.Atan2(f.x, f.z) : t.eulerAngles.y * Mathf.Deg2Rad; float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw);
            var map = MapInfo.Current; var pic = map && map.minimap; if (map != _map) { _map = map; if (pic) _mat.SetTexture(MapTex, map.minimap); }
            _mat.SetVector(Rot, new Vector4(c, s)); _mat.SetVector(World, new Vector4(at.x, at.z, Metres, pic ? 1 : 0)); if (pic) { var r = map.minimapRect; _mat.SetVector(View, new Vector4((at.x - r.x) / r.width, (at.z - r.y) / r.height, Metres / r.width, Metres / r.height)); }
            var k = R / Metres; Vector2 To(Vector3 p) { var x = p.x - at.x; var z = p.z - at.z; return new Vector2(x * c - z * s, x * s + z * c) * k; }
            var b = _blips.Blips; b.Clear(); var all = Actor.All;
            for (var i = 0; i < all.Count; i++)
            {
                var a = all[i]; if (a == me || !a.IsAlive) continue; var foe = me ? me.IsHostileTo(a) : a.Team == Team.Bravo; float alpha = 1;
                if (foe) { if (!HudState.Recon || a.OffRadar) { if (!_fired.TryGetValue(a, out var when)) continue; var age = Time.time - when; if (age > 2.4f) continue; alpha = 1 - Ease.Ramp(age, 1.2f, 2.4f); } }
                var p = To(a.transform.position); var m = p.magnitude; if (m > R - 8) { if (foe || m > R * 2.2f) continue; p *= (R - 8) / m; }
                if (foe) b.Add(new MapBlips.Blip { Pos = p, Size = 10, C = Style.Foe.A(alpha) }); else { var d = a.AimDirection; b.Add(new MapBlips.Blip { Pos = p, Size = 13, C = Style.Friend, Arrow = true, Angle = Mathf.Atan2(d.x, d.z) - yaw }); }
            }
            b.Add(new MapBlips.Blip { Size = 17, C = Style.Amber, Arrow = true }); _blips.Yaw = yaw; _blips.SetVerticesDirty();
            _north.rectTransform.anchoredPosition = new Vector2(-s, c) * (R - 9);
            var os = Match.Current?.Objectives; var n = os?.Count ?? 0;
            for (var i = 0; i < 4; i++)
            {
                _objBack[i].Show(i < n); if (i >= n) continue; var o = os[i]; if (_objSeen[i] != o) { _objSeen[i] = o; _obj[i].text = o.Label; } var p = To(o.Position); var m = p.magnitude; if (m > R - 15) p *= (R - 15) / m;
                _objBack[i].rectTransform.anchoredPosition = p; var col = Style.Of(o.Owner, me ? me.Team : Team.Alpha); _objBack[i].Second = col; _obj[i].color = col;
            }
        }
    }
}
