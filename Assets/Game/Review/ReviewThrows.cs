using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hardscope
{
    /// <summary>Whatever is thrown or launched stays on this side of what stands right in front of you: every centimetre from 0.30 to 0.90 m, standing, crouched and lying. Only friends let it pass.</summary>
    public class ReviewThrows : Scenario
    {
        const BindingFlags Own = BindingFlags.NonPublic | BindingFlags.Instance; const float Size = 0.05f; const int Solid = 1 << Layers.Default | 1 << Layers.BulletClip | 1 << Layers.Hitbox;
        public override string Scene => ReviewRange.Ground;
        static readonly Collider[] Near = new Collider[32];
        readonly List<GameObject> _things = new(); readonly List<(string name, Projectile it)> _out = new(); Actor _friend, _enemy;

        /// <summary>A thick block whose near face stands at this distance from a point. With an owner it is a body.</summary>
        void Block(Vector3 from, Vector3 way, float distance, Actor owner = null, float thick = 2f, float side = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.layer = owner ? Layers.Hitbox : Layers.Default; g.GetComponent<Renderer>().enabled = false; var turn = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up);
            g.transform.SetPositionAndRotation(from + way * (distance + thick * 0.5f) + turn * Vector3.right * side, turn); g.transform.localScale = new Vector3(4f, 4f, thick); if (owner) { var box = g.AddComponent<Hitbox>(); box.Owner = owner; box.Zone = HitZone.Chest; } _things.Add(g);
        }

        static bool InSomething(Actor by, Vector3 at, float size)
        {
            var n = Physics.OverlapSphereNonAlloc(at, size, Near, Solid, QueryTriggerInteraction.Ignore);
            for (var k = 0; k < n; k++) { var box = Near[k].GetComponent<Hitbox>(); if (!box || box.Owner && by.IsHostileTo(box.Owner)) return true; }
            return false;
        }

        /// <summary>30 31 32 40 as "30-32 40".</summary>
        static string Spans(List<int> l) { var s = ""; for (var i = 0; i < l.Count; i++) if (i == 0 || l[i] != l[i - 1] + 1) { var j = i; while (j + 1 < l.Count && l[j + 1] == l[j] + 1) j++; s += (s == "" ? "" : " ") + (j > i ? $"{l[i]}-{l[j]}" : $"{l[i]}"); } return s; }

        /// <summary>All of them in one frame, by the ways the game uses: the hand, the launcher, and the arm of a bot.</summary>
        void ThrowAll(PlayerActor p)
        {
            var w = p.Weapons; var hand = typeof(PlayerWeapons).GetMethod("ReleaseThrow", Own); var which = typeof(PlayerWeapons).GetField("_lethalInHand", Own); var before = Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude); _out.Clear();
            void Add(string name, Action go) { go(); foreach (var x in Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude)) if (!before.Contains(x) && _out.All(o => o.it != x)) _out.Add((name, x)); }
            foreach (var l in new[] { LethalType.Frag, LethalType.Sticky }) { w.Lethal = l; w.LethalCount = 1; which.SetValue(w, true); Add(l.ToString().ToLowerInvariant(), () => hand.Invoke(w, null)); }
            foreach (var c in new[] { TacticalType.Smoke, TacticalType.Flash }) { w.Tactical = c; w.TacticalCount = 1; which.SetValue(w, false); Add(c.ToString().ToLowerInvariant(), () => hand.Invoke(w, null)); }
            Add("gl6", () => ThrowableService.Launch(new Shot { Shooter = p, Weapon = WeaponCatalog.Get("gl6"), Origin = p.EyePosition, Direction = p.View.Forward, DamageMul = 1f }, p.Velocity));
            Add("bot", () => Throwables.Current.Throw(p, LethalType.Frag, p.EyePosition + p.View.Forward * 0.35f, p.View.Forward * ThrowableService.ThrowSpeed));
        }

        public override IEnumerator Run(ScenarioRunner t)
        {
            var home = new Vector3(-6, 150, 0); var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.layer = Layers.Default; floor.transform.localScale = new Vector3(60, 1, 60); floor.transform.position = home + Vector3.down * 0.5f; Physics.SyncTransforms();
            GameSettings.Data.autoSprint = false; var p = ScriptedInput.Enter(out var h, home, 0); ScriptedInput.Blind(p); _friend = Dummy.Place(home + new Vector3(20, 0, 0)); _friend.Team = p.Team; _enemy = Dummy.Place(home + new Vector3(-20, 0, 0), 1e9f); yield return new WaitForSeconds(1.2f);
            foreach (var stance in new[] { Stance.Stand, Stance.Crouch, Stance.Prone })
            {
                h.Rest(); p.Spawn(home, 0, new Loadout()); ScriptedInput.Blind(p); yield return new WaitForSeconds(0.5f); h.Crouch = stance == Stance.Crouch; h.Prone = stance == Stance.Prone; yield return new WaitForSeconds(1.2f); t.Expect(p.Stance == stance, $"{stance}: eye {p.EyePosition.y - home.y:0.00} m above the floor");
                foreach (var what in new[] { "a wall", "a corner", "a ceiling", "the floor", "a wall behind a friend", "an enemy", "a friend", "an edge beside the line of sight" })
                {
                    var thrown = 0; var wrong = new SortedDictionary<string, List<int>>(); var goesOn = what is "a friend" or "an edge beside the line of sight"; var last = what.StartsWith("an edge") ? 69 : 90; p.View.SetAim(0, what == "a ceiling" ? 86 : 0); yield return null; yield return null;
                    for (var cm = 30; cm <= last; cm++)
                    {
                        var d = cm * 0.01f; p.ResetHealth(1e9f);
                        if (what == "the floor") { var high = p.EyePosition.y - home.y; if (high > d) continue; p.View.SetAim(0, -Mathf.Asin(high / d) * Mathf.Rad2Deg); yield return null; yield return null; }
                        var eye = p.EyePosition; var ahead = p.View.Forward;
                        switch (what)
                        {
                            case "a wall": Block(eye, ahead, d); break;
                            case "a corner": for (var s = -45; s <= 45; s += 90) Block(eye, Quaternion.Euler(0, s, 0) * ahead, d * 0.7071f); break;
                            case "a ceiling": Block(eye, Vector3.up, d); break;
                            case "a wall behind a friend": Block(eye, ahead, 0.02f, _friend, d - 0.02f); Block(eye, ahead, d); break;
                            case "an enemy": Block(eye, ahead, d, _enemy); break;
                            case "a friend": Block(eye, ahead, 0.02f, _friend, d - 0.02f); break;
                            case "an edge beside the line of sight": Block(eye, ahead, d, null, 2f, 2f + Size + 0.02f); break;
                        }
                        Physics.SyncTransforms(); ThrowAll(p); thrown += _out.Count; var bad = new HashSet<string>(); if (_out.Count != 6) bad.Add("not thrown");
                        for (var f = 0; f < 6; f++) { foreach (var (name, x) in _out) if (x.gameObject.activeSelf && InSomething(p, x.transform.position, name == "sticky" ? 0.02f : Size - 0.01f)) bad.Add(name); yield return null; }
                        foreach (var (name, x) in _out)
                        {
                            var far = Vector3.Dot(x.transform.position - eye, ahead); if (goesOn && far < 1.4f) bad.Add(name + " held back"); if (name == "sticky" && what is "a wall" or "an enemy" && Mathf.Abs(far - d) > 0.06f) bad.Add("sticky does not stick");
                            if (x.gameObject.activeSelf) { x.gameObject.SetActive(false); x.Pool.Push(x); }
                        }
                        foreach (var g in _things) { g.SetActive(false); Object.Destroy(g); } _things.Clear(); foreach (var b in bad) { if (!wrong.TryGetValue(b, out var at)) wrong[b] = at = new List<int>(); at.Add(cm); }
                    }
                    if (thrown > 0) t.Expect(wrong.Count == 0, $"{stance}, {what}: {thrown} thrown, " + (wrong.Count == 0 ? goesOn ? "all go on" : "none gets into it" : string.Join("; ", wrong.Select(x => $"{x.Key} at {Spans(x.Value)} cm"))));
                }
            }
            Object.Destroy(p.gameObject); Object.Destroy(_friend.gameObject); Object.Destroy(_enemy.gameObject); Object.Destroy(floor); GameSettings.Data.autoSprint = true; yield return null;
        }
    }
}
