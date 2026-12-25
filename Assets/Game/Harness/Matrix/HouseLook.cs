using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>
    /// The White House as the player sees it in the finished game: gun in hand, HUD, the size of the owner's screen. First how a night begins by itself, then one still from every place, then the same with the power on.
    /// Lists materials whose shader is missing or does not run here (they would be pink) and objects without a material.
    /// python3 -I Tools/app.py play HouseLook .swarm/look --seconds 300     -- -hsViews "name:x,y,z,yaw,pitch;P_name:..." for other places (eyes, pitch down is positive, P_ = with power; same numbers as u.py shots)
    /// -hsMap ZM_Blackridge or MP_Highline: the same on another map. -hsSay "Take the KR-74": something to use hangs before the eyes and says so (a match has nothing to buy). L_name: the magazine is nearly empty. -hsHud 0.8: size of the HUD, the owner's by default.
    /// </summary>
    public class HouseLook : ReelStage
    {
        static string Map => ScenarioRunner.Arg("-hsMap", WhiteHouse);
        public override MatchConfig Config => On(Map);
        const string Usual = "hall1:0,1.68,8.6,180,3;hall2:-5.6,1.68,3.2,38,4;cross1:-13.2,1.68,0.6,92,4;cross2:13.2,1.68,0.9,267,4;blue1:0,1.68,-2.4,180,6;blue2:-4.4,1.68,-8.2,62,6;dining1:-14.8,1.68,-0.2,226,7;dining2:-22.9,1.68,-1.9,132,8;ball1:14.8,1.68,0.5,75,5;ball3:22.6,1.68,8.6,236,6;" +
            "stairA:8.8,1.7,3.2,8,-6;stairB:9.6,4.4,9.6,150,-14;hallE:11.8,7.1,1.6,262,2;hallMid:-0.5,7.1,-0.6,282,1;pane:-3.5,7.1,0.1,0,4;heli:11,0.5,-34,55,0;helinear:13.6,0.5,-32,40,4;" +
            "P_hall1:0,1.68,8.6,180,3;P_dining1:-14.8,1.68,-0.2,226,7;P_ball1:14.8,1.68,0.5,75,5;P_hallE:11.8,7.1,1.6,262,2;P_pane:-3.5,7.1,0.1,0,4;P_corr1:-41,.48,-2,270,3;P_oval1:-43,.48,-5.6,200,3;P_vault:0,-3.9,2.4,180,2";

        public override IEnumerator Run(ScenarioRunner t)
        {
            T = t; var began = Time.realtimeSinceStartup; GameSettings.Data.hudScale = float.Parse(ScenarioRunner.Arg("-hsHud", "0.8"), CultureInfo.InvariantCulture);
            if (Map == WhiteHouse) { yield return t.Until(() => ZombiesMode.Current && ZombiesMode.Current.Phase == MatchPhase.Playing && Local.Player != null, 25, "a night begins by itself"); if (t.Wants("start")) { yield return W(3); yield return t.Still("start", "Three seconds after the night begins", hud: true); yield return W(9); yield return t.Still("start12", "Twelve seconds after", hud: true); } Census(); }
            yield return Enter(Map); var m = ZombiesMode.Current; if (Map == WhiteHouse) ZmSecret.Asleep = true; Me.GiveWeapon(WeaponCatalog.Get("carbine")); if (m) foreach (var g in m.Gates.ToList()) if (g.Key != ZmGate.Lock.Power) g.Open(Me.transform.position); yield return W(3);
            Says says = null; if (ScenarioRunner.Arg("-hsSay") is { } words) { says = new GameObject("Says") { layer = Layers.Interact }.AddComponent<Says>(); says.Words = words; var box = says.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = Vector3.one * 0.3f; }
            var lit = false; foreach (var v in (ScenarioRunner.Arg("-hsViews") ?? Usual).Split(';', StringSplitOptions.RemoveEmptyEntries).OrderBy(v => v.StartsWith("P_") ? 1 : 0))
            {
                var name = v.Split(':')[0].Trim(); var n = v.Split(':')[1].Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); if (!t.Wants(name)) continue;
                if (name.StartsWith("P_") && !lit) { lit = true; m.TurnPowerOn(); yield return W(8); } if (says) says.gameObject.SetActive(!name.StartsWith("L_")); if (says) says.transform.position = new Vector3(n[0], n[1], n[2]) + Quaternion.Euler(n[4], n[3], 0) * Vector3.forward;
                Mine(); Hands.Rest(); var feet = new Vector3(n[0], n[1] - 1.68f, n[2]); Me.Teleport(Ground(feet), n[3]); yield return null; Me.View.SetAim(n[3], -n[4]); yield return W(1.2f); Me.View.SetAim(n[3], -n[4]); yield return null;
                if (name.StartsWith("L_")) { for (var end = Time.time + 8; Time.time < end && HudState.Mag > HudState.MagSize / 4;) { Hands.Fire = true; yield return null; } Hands.Rest(); yield return W(0.6f); Me.View.SetAim(n[3], -n[4]); yield return null; }
                var eye = Me.EyePosition; if (Mathf.Abs(eye.x - n[0]) > 0.6f || Mathf.Abs(eye.z - n[2]) > 0.6f || Mathf.Abs(eye.y - n[1]) > 0.7f) t.Log($"{name}: the eyes are at {eye:0.0}, not at ({n[0]:0.0}, {n[1]:0.0}, {n[2]:0.0})"); yield return t.Still(name, name, hud: true); if (!string.IsNullOrEmpty(HudState.Prompt)) t.Log($"{name}: \"{HudState.Prompt}\"");
            }
            t.Log($"{Time.realtimeSinceStartup - began:0} s in all");
        }

        /// <summary>What would be pink or invisible.</summary>
        void Census()
        {
            var bad = new Dictionary<string, List<string>>(); var all = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include); void Say(string what, Renderer r) { if (!bad.TryGetValue(what, out var l)) bad[what] = l = new(); l.Add($"{r.name} {r.transform.position:0.0}"); }
            foreach (var r in all) { var none = true; foreach (var x in r.sharedMaterials) { if (!x) continue; none = false; if (!x.shader || x.shader.name == "Hidden/InternalErrorShader") Say($"{x.name}: its shader is missing", r); else if (!x.shader.isSupported) Say($"{x.name}: {x.shader.name} does not run here", r); } if (none && r.enabled && r is not (ParticleSystemRenderer or TrailRenderer or LineRenderer)) Say("no material", r); }
            foreach (var b in bad.OrderByDescending(b => b.Value.Count)) T.Log($"   {b.Value.Count} x {b.Key}: {string.Join(", ", b.Value.Take(4))}"); T.Expect(bad.Keys.All(k => k == "no material"), $"{all.Length} renderers, every shader runs");
        }
    }
}
