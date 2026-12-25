using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardscope
{
    /// <summary>The HUD over the real player's own guns, the same moments on sand, at dusk and at night: python3 -I Tools/app.py play HudMoments .swarm/moments --seconds 600 -- -hsShotScale 2 [-hsParts stage,guns,live]
    /// stage: a pretend match in a quiet map, so two runs can be laid side by side. guns: all of them, hip and aimed, and a map of the screen where any of them covers it. live: real matches, real kills, real medals.</summary>
    public class HudMoments : Scenario
    {
        public override string Scene => GameSession.MenuScene;
        static readonly (string tag, string map, MarkerType spawn)[] Places = { ("sand", "MP_Outpost", MarkerType.SpawnAlpha), ("dusk", "MP_Drydock", MarkerType.SpawnAlpha), ("night", "ZM_Blackridge", MarkerType.ZmPlayerSpawn) };
        PlayerActor _p; ScriptedInput _h; FakeGame _g; static WaitForSeconds W(float s) => new(s);

        public override IEnumerator Run(ScenarioRunner t)
        {
            var parts = ScenarioRunner.Arg("-hsParts", "stage,guns,live"); InputHints.Forced = Device.Trackpad;
            foreach (var (tag, map, spawn) in Places)
            {
                if (parts.Contains("stage")) { yield return Enter(map, spawn); yield return Moments(t, tag); }
                if (parts.Contains("guns") && tag != "dusk") { yield return Enter(map, spawn); yield return Guns(t, tag); }
            }
            HudState.Clear(); Match.Current = null; if (parts.Contains("live")) { yield return Live(t, "MP_Outpost"); yield return Live(t, "MP_Drydock"); yield return Undead(t); }
        }

        IEnumerator Enter(string map, MarkerType spawn)
        {
            yield return SceneManager.LoadSceneAsync(map); yield return null; // the spawn with the farthest view ahead: the same one every time, and not a wall
            var s = MapMarker.Find(spawn).Select(m => m.transform).OrderByDescending(m => Physics.Raycast(m.position + Vector3.up * 1.6f, m.forward, out var h, 90, Layers.SightMask, QueryTriggerInteraction.Ignore) ? h.distance : 90).ThenBy(m => m.position.x).First(); _p = ScriptedInput.Enter(out _h, s.position, s.eulerAngles.y); _p.Invulnerable = true;
            _g = new FakeGame(_p.Camera); Object.Destroy(_g[0].gameObject); _g.Actors[0] = _p; Local.Player = _p; Local.View = _p.Camera; HudState.Visible = true; yield return W(1f);
        }
        void Take(string gun) { _h.Rest(); var s = _p.transform; _p.Spawn(s.position, _p.View.AimYaw, new Loadout { primary = gun, secondary = gun == "p9" ? "carbine" : "p9" }); }
        void Kill(int who, bool head, params (string id, string title, int points)[] medals)
        {
            var foe = _g[who]; _g.Hit(_p, foe, head ? HitZone.Head : HitZone.Chest, true); _g.Kill(_p, foe, head ? HitZone.Head : HitZone.Chest, _p.CurrentWeapon); GameEvents.RaiseScore(_p, 100, "KILL"); foreach (var (id, title, points) in medals) GameEvents.RaiseMedal(_p, id, title, points);
        }
        static void Ready(int n) { for (var i = 0; i < HudState.Streaks.Count; i++) { var s = HudState.Streaks[i]; s.Ready = i < n; HudState.Streaks[i] = s; } }

        IEnumerator Moments(ScenarioRunner t, string tag)
        {
            // Nothing going on: what is on the screen then has to earn its place.
            _g.Phase = MatchPhase.Playing; HudState.StreakKills = 0; Ready(0); Take("carbine"); yield return W(5.5f); t.Shot($"0_calm_{tag}");
            // Three kills in two seconds through the scope, the last one earns a streak.
            Take("longbow"); yield return W(1.6f); _h.Ads = true; yield return W(1.3f); HudState.StreakKills = 2;
            Kill(7, true, ("quickscope", "QUICKSCOPE", 75), ("headshot", "HEADSHOT", 50)); yield return W(0.8f); Kill(8, false, ("quickscope", "QUICKSCOPE", 75), ("longshot", "LONGSHOT", 50), ("multi2", "DOUBLE KILL", 50)); yield return W(0.8f);
            Kill(9, true, ("headshot", "HEADSHOT", 50), ("multi3", "TRIPLE KILL", 100)); HudState.StreakKills = 3; Ready(1); GameEvents.Announce("RECON SWEEP", $"Ready. Press {Bindings.Hint("streak1", "3")}", AnnounceKind.Streak); yield return W(0.45f); t.Shot($"1_scoped_{tag}");
            // One kill over iron sights.
            Take("ak"); Ready(0); yield return W(2.8f); _h.Ads = true; yield return W(0.8f); Kill(10, true, ("headshot", "HEADSHOT", 50), ("longshot", "LONGSHOT", 50)); yield return W(0.4f); t.Shot($"2_medal_{tag}");
            // Bad news from the hip, then a reward with two streaks lit.
            Take("longbow"); yield return W(3.4f); GameEvents.Announce("ENEMY MORTAR STRIKE", "Halvard", AnnounceKind.Bad); yield return W(0.5f); t.Shot($"3_banner_{tag}"); yield return W(3f);
            HudState.StreakKills = 5; Ready(2); Kill(11, false, ("revenge", "REVENGE", 25), ("streak5", "HOT STREAK", 50)); GameEvents.Announce("MORTAR STRIKE", $"Ready. Press {Bindings.Hint("streak2", "4")}", AnnounceKind.Streak); yield return W(0.5f); t.Shot($"4_streak_{tag}");
            Take("carbine"); yield return W(3.2f); _p.Weapons.Current.Mag = 5; yield return W(0.4f); t.Shot($"5_low_{tag}"); _h.Reload = true; yield return null; _h.Reload = false; yield return W(_p.CurrentWeapon.reloadTime * 0.5f); t.Shot($"6_reload_{tag}"); yield return W(3f);
            var (left, a, b) = (_g.TimeLeft, _g.A, _g.B); (_g.TimeLeft, _g.A, _g.B) = (7.4f, 71, 73); yield return W(1); t.Shot($"7_end_{tag}"); (_g.TimeLeft, _g.A, _g.B) = (left, a, b);
        }

        const int Mw = 432, Mh = 279;
        IEnumerator Guns(ScenarioRunner t, string tag)
        {
            var maps = new int[3][]; for (var i = 0; i < 3; i++) maps[i] = new int[Mw * Mh]; int n = 0, on = 0;
            foreach (var w in WeaponCatalog.Instance.weapons.Where(w => w.weaponClass != WeaponClass.Melee))
            {
                void Tell(string pose, string said) { if (said[0] == 'O') on++; t.Log($"{w.id} {pose} {said}"); }
                Take(w.id); yield return W(w.drawTime + 3.2f); t.Shot($"g_{tag}_{n:00}_{w.id}_hip", null, 1440, 931); if (tag == "sand") Tell("hip", Cover(maps[0])); _h.Ads = true; yield return W(1f); t.Shot($"g_{tag}_{n:00}_{w.id}_aim", null, 1440, 931); if (tag == "sand") Tell("aim", Cover(maps[1])); _h.Ads = false; yield return W(0.4f);
                if (tag == "sand") { _p.Weapons.Current.Mag = 1; _h.Reload = true; yield return null; _h.Reload = false; for (var i = 0; i < 2; i++) { yield return W(w.shellReload ? 0.5f : w.reloadTime * 0.33f); t.Log($"{w.id} reload {Cover(maps[2])}"); } } n++;
            }
            t.Expect(n == 15, $"all fifteen guns photographed ({n})"); if (tag != "sand") yield break; t.Expect(on == 0, $"ammunition clear of every gun, hip and aimed ({on} times on one)"); var pic = new Texture2D(Mw, Mh, TextureFormat.RGB24, false); pic.SetPixels32(Enumerable.Range(0, Mw * Mh).Select(i => new Color32((byte)Mathf.Min(255, maps[0][i] * 17), (byte)Mathf.Min(255, maps[1][i] * 17), (byte)Mathf.Min(255, maps[2][i] * 8), 255)).ToArray()); File.WriteAllBytes(Path.Combine(t.OutDir, "cover.png"), pic.EncodeToPNG());
        }
        /// <summary>Adds one wherever the gun and the hands hide the world, and tells how high they reach near the right edge and what of the ammo block lies on them.</summary>
        string Cover(int[] into)
        {
            var layers = _p.View.Gun.cullingMask; Color32[] Snap(bool gun) { _p.View.Gun.cullingMask = gun ? layers : 0; var x = new Texture2D(2, 2); x.LoadImage(Capture.Render(_p.Camera, Mw, Mh, false)); var c = x.GetPixels32(); Object.Destroy(x); return c; }
            var on = new bool[Mw * Mh]; if (!HudState.ScopeOverlay) { var a = Snap(true); var b = Snap(false); _p.View.Gun.cullingMask = layers; for (var i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 40) { on[i] = true; into[i]++; } }
            var unit = 1080f / Mh; int Top(int wide) { var top = 0; for (var x = Mw - (int)(wide / unit); x < Mw; x++) for (var y = 0; y < Mh * 0.7f; y++) if (on[y * Mw + x]) top = Mathf.Max(top, y); return (int)(top * unit); }
            var root = (RectTransform)HudRoot.I.Canvas.transform; var said = $"reaches {Top(80)} {Top(120)} {Top(160)} {Top(200)} {Top(240)}"; var lies = 0;
            foreach (var g in root.GetComponentsInChildren<UnityEngine.UI.Graphic>().Where(g => g.enabled && g.color.a > 0.02f && g.name != "Ground" && g.transform.parent.name == "Ammo"))
            {
                var r = g is TMPro.TextMeshProUGUI t ? new Rect(t.textBounds.min, t.textBounds.size) : g is Ticks k ? new Rect(k.rectTransform.rect.xMax - k.Step * Mathf.Min(HudState.MagSize, 200 / k.Step), k.rectTransform.rect.y, k.Step * Mathf.Min(HudState.MagSize, 200 / k.Step), k.rectTransform.rect.height) : g.rectTransform.rect; var hit = 0;
                for (var i = 0; i < 100; i++) { var at = root.InverseTransformPoint(g.transform.TransformPoint(r.min + Vector2.Scale(r.size, new Vector2(i % 10 / 9f, i / 10 / 9f)))); int x = (int)((at.x / root.rect.width + 0.5f) * Mw), y = (int)((at.y / root.rect.height + 0.5f) * Mh); if (x >= 0 && y >= 0 && x < Mw && y < Mh && on[y * Mw + x]) hit++; }
                if (hit > 0) { lies += hit; said += $", {g.name} {hit}%"; }
            }
            return (lies > 0 ? "ON THE GUN " : "clear ") + said;
        }

        IEnumerator Live(ScenarioRunner t, string map)
        {
            var tag = map.Substring(3); GameSession.Start(new MatchConfig { scene = map, mode = GameMode.TeamDeathmatch, friendlyBots = 5, enemyBots = 6, scoreLimit = 75 }); yield return MenuGallery.Loaded(); yield return t.Until(() => Match.Current != null, 10, map + " starts"); yield return W(0.4f); Match.Current.RequestSpawn(new Loadout { primary = "longbow", secondary = "p9" });
            yield return t.Until(() => Match.Current.Phase == MatchPhase.Playing && Local.Player != null, 15, map + " plays"); _p = (PlayerActor)Local.Player; _p.Source = _h = new ScriptedInput(); _p.Invulnerable = true; yield return W(7f); _h.Ads = true;
            for (var i = 0; i < 3; i++) { var foe = Actor.All.Where(a => a.IsAlive && a.IsHostileTo(_p)).OrderBy(a => (a.transform.position - _p.transform.position).sqrMagnitude).First(); var to = foe.EyePosition - _p.EyePosition; _p.View.SetAim(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg); yield return W(i == 0 ? 1.2f : 0.75f); foe.Invulnerable = false; foe.ApplyDamage(new DamageInfo { Amount = 900, Attacker = _p, Weapon = _p.CurrentWeapon, Type = DamageType.Bullet, Zone = HitZone.Head, Distance = to.magnitude, Point = foe.EyePosition, Direction = to.normalized, Force = 40, Flags = ShotFlags.QuickScope }); }
            yield return W(0.4f); t.Shot($"live_{tag}_kills"); _h.Rest(); yield return W(2.6f); t.Shot($"live_{tag}_hip"); _p.Invulnerable = false; var by = Actor.All.First(a => a.IsHostileTo(_p)); _p.ApplyDamage(new DamageInfo { Amount = 900, Attacker = by, Weapon = WeaponCatalog.Get("longbow"), Zone = HitZone.Head, Distance = 48, Direction = Vector3.forward, Type = DamageType.Bullet }); yield return W(1.1f); t.Shot($"live_{tag}_death"); yield return W(5f);
        }
        IEnumerator Undead(ScenarioRunner t)
        {
            GameSession.Start(new MatchConfig { mode = GameMode.Zombies, scene = "ZM_Blackridge" }); yield return MenuGallery.Loaded(); yield return t.Until(() => Match.Current is { Phase: MatchPhase.Playing } && HudState.Visible, 20, "Blackridge plays"); yield return W(0.8f); t.Shot("live_undead_start"); yield return W(9f); GameEvents.Announce("DOUBLE PAY", "Everything pays twice", AnnounceKind.Good); yield return W(0.5f); t.Shot("live_undead_banner"); GameSession.ToMenu(); yield return MenuGallery.Loaded();
        }
    }
}
