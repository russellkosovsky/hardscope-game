using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// 7. When the oath is kept, the sky over the house turns red. On the South Lawn it is 1814, and the General comes: his coat of fire takes every bullet, but near the fountain he steams. Whoever bursts the valve that gurgles while he stands there puts him out for eight seconds.
    /// He drives burning standards into the ground that call the dead; they can be pulled out. At last he burns out by himself.
    /// Whoever leaves him alone for a minute finds him again as wounded as he was. When he falls it is morning.
    /// </summary>
    public sealed class GeneralPart : SecretPart
    {
        public override SecretStep Step => SecretStep.General;
        /// <summary>Seconds he is open; the water shoots up; until the next valve has pressure; a valve holds it when nobody comes. Metres round the basin in which he steams and gets wet.</summary>
        public const float Doused = 8f, Water = 7f, Refills = 5f, Tired = 26f, Splash = 2f; const float Lawn = 27f, Alone = 60f, Points = 2500;
        QuestMark _fountain; float _radius; public readonly QuestValve[] Valves = new QuestValve[3]; readonly List<QuestMark> _spots = new(); readonly List<QuestStandard> _standards = new(); Light _shine; readonly List<GameObject> _mist = new(); float _drop; int _valve, _hints, _dry; float _in; bool _open; float _next, _waterUntil, _here, _away, _again; QuestBoss _general; float _left; bool _met; public QuestBoss General => _general; public QuestMark Fountain => _fountain; public int Works => _valve; public bool WaterUp => Time.time < _waterUntil; public int Standards => _standards.Count; public int Soaked { get; private set; } public IReadOnlyList<QuestStandard> Up => _standards;
        string Zone => string.IsNullOrEmpty(_fountain.Zone) ? "lawn" : _fountain.Zone;

        public override void Build()
        {
            var real = S.Has("fountain"); if (real) _fountain = S.Mark("fountain"); else if (S.Has("valve_1") && S.Has("valve_2") && S.Has("valve_3")) { var mid = (S.Mark("valve_1").At + S.Mark("valve_2").At + S.Mark("valve_3").At) / 3f; _fountain = new QuestMark { Id = "fountain", At = mid, Turn = Quaternion.identity, Radius = 3f, Size = Vector3.one, Zone = S.Mark("valve_1").Zone }; } else _fountain = S.Mark("fountain", "oathstone", 7f);
            _radius = Mathf.Clamp(_fountain.Radius, 1.5f, 6f); if (!_fountain.Real && !S.Has("valve_1")) { var t = S.Put(_fountain, "fountain"); QuestArt.Block(t, "Basin", PrimitiveType.Cylinder, new Vector3(0, 0.05f, 0), new Vector3(3f, 0.05f, 3f), QuestArt.Stone); }
            for (var i = 0; i < 3; i++) { Valves[i] = QuestValve.Make(S, S.Mark("valve_" + (i + 1), "fountain", 4f), Burst); if (S.Has("standard_" + (i + 1))) _spots.Add(S.Mark("standard_" + (i + 1))); }
            var pool = S.Put(_fountain, "water"); _shine = QuestArt.Lamp(pool, Vector3.up * 1.6f, new Color(0.5f, 0.72f, 1f), 0f, 13f); _shine.enabled = false; _valve = Plan.Valve; QuestBoss.Planting += Plant; QuestBoss.Fountain(_fountain.At, _radius + Splash);
        }

        public override void Begin() { QuestBoss.Quiet = Mode.Events.Hold = true; ZmEra.Ensure().Go(ZmEra.Era.Then, 6f); Play2D("era_1814"); S.Say("AUGUST 1814", "The General is on the lawn", 7f, AnnounceKind.Bad); _next = Time.time + 8f; }

        /// <summary>He is on the lawn: by the map's own zones, or near the fountain on a map without.</summary>
        bool OnLawn { get { var z = Mode.HeroZone; if (!string.IsNullOrEmpty(z) && _fountain.Real) return z == Zone || z == "lawn"; var to = Hero.transform.position - _fountain.At; return Mathf.Abs(to.y) < 3f && to.magnitude < Lawn; } }

        public override void Tick(float dt, float now)
        {
            if (Done) return; var here = OnLawn; _here = here ? _here + dt : 0f; _away = here ? 0f : _away + dt; Pressure(now);
            if (_general == null) { if (_here > 2.5f && now > _again && Mode.HeroUp) Come(now); return; }
            if (_general.Gone)
            {
                if (_general.Slain) { Morning(); return; } _general = null; _again = now + 6f; return;      // taken away by something else: he is not beaten, he comes back
            }
            // Whoever has not read the newspaper, or has forgotten it: after a while of bullets that do nothing, and once more.
            if (Soaked == 0 && _general.CoatOn && _hints < 2 && (_in += dt) > (_hints == 0 ? 22f : 60f)) { if (_hints++ == 0) S.Say("HIS FIRE TAKES EVERY BULLET", "It hisses when he is near the fountain"); else S.Say("A VALVE AT THE FOUNTAIN SHAKES", "Water wants out of it"); }
            if (_general.Part > 2) S.Once("THE FIRE HAS LEFT HIM", "He is slow now, and every bullet bites", 1f, AnnounceKind.Good); else if (_open && _general.CoatOn) S.Once("HE BURNS AGAIN", "The fountain gathers new water"); _open = !_general.CoatOn;
            _left = _general.Health; if (_away > Alone) { _left = _general.Health; _general.Withdraw(); _general = null; Clear(); _again = now + 3f; S.Say("THE GENERAL TURNS BACK", "He waits on the lawn, as wounded as he was"); }
        }
        void Come(float now)
        {
            var at = _fountain.Point(0, 0, -(_radius + 9f)); foreach (var m in MapMarker.Find(MarkerType.ZmBoss)) if (m.id == "general") at = m.transform.position; at = QuestBoss.Reachable(Mode, at); var to = Hero.transform.position - at; to.y = 0f; _general = QuestBoss.Call("general", at, to.sqrMagnitude > 0.1f ? Quaternion.LookRotation(to) : Quaternion.identity, _met ? _left : 0f); if (_general == null) _again = now + 2f; else { _met = true; S.State.Progress(); }
        }

        // ---- The fountain ----

        /// <summary>One valve works at a time. Nobody hurries: it holds its pressure for a while, then another has it.</summary>
        void Pressure(float now)
        {
            if (_shine.enabled && now > _waterUntil) { Dry(); if (!_soaking && _general is { CoatOn: true } && _dry++ < 2) S.Say("THE WATER FALLS BACK", "He stood too far from the fountain"); } if (WaterUp) { Shoots(now); Wet(); return; }
            if (now < _next) return; for (var i = 0; i < 3; i++) Valves[i].Set(false); _valve = (_valve + 1) % 3; Valves[_valve].Set(true); _next = now + Tired;
        }
        void Burst(QuestValve v) { _waterUntil = Time.time + Water; _next = _waterUntil + Refills; _soaking = false; _shine.enabled = true; for (var i = 0; i < 3; i++) Mist("env/spray", 0.5f, i * 60f); Mist("env/steam", 0.6f, 0f); }
        void Mist(string id, float high, float turn) { var g = Services.Vfx.Play(id, _fountain.At + Vector3.up * high, Quaternion.Euler(0, turn, 0)); if (g) _mist.Add(g); }
        /// <summary>Columns of water out of the whole basin, one close behind the other, highest in the middle; at the end they sink.</summary>
        void Shoots(float now)
        {
            var left = Mathf.Clamp01((_waterUntil - now) / 1.3f); _shine.intensity = 5f * left * (0.8f + 0.4f * Mathf.PerlinNoise(now * 6f, 2f)); if (now < _drop) return; _drop = now + 0.055f;
            var r = Random.Range(0.1f, 0.9f); Services.Vfx.Play("impact/water", _fountain.At + Quaternion.Euler(0, Random.value * 360f, 0) * Vector3.forward * (r * _radius) + Vector3.up * 0.5f, Quaternion.LookRotation(Vector3.up, Vector3.forward), null, Mathf.Lerp(9f, 4.5f, r) * Mathf.Lerp(0.4f, 1f, left));
        }
        /// <summary>What goes on by itself is let run out, then goes back.</summary>
        void Dry() { _shine.enabled = false; var old = _mist.ToArray(); _mist.Clear(); foreach (var g in old) if (g) foreach (var p in g.GetComponentsInChildren<ParticleSystem>()) p.Stop(false, ParticleSystemStopBehavior.StopEmitting); S.StartCoroutine(Away(old)); }
        static IEnumerator Away(GameObject[] old) { yield return new WaitForSeconds(3f); foreach (var g in old) if (g) g.SetActive(false); }
        bool _soaking;
        /// <summary>Whoever stands at the basin while it shoots up gets wet: also a moment later, if he walks into it.</summary>
        void Wet()
        {
            foreach (var s in _standards.ToArray()) if (s && Vector3.ProjectOnPlane(s.transform.position - _fountain.At, Vector3.up).magnitude < _radius + Splash) s.Out();      // what burns beside it goes out as well
            if (_general == null || _soaking) return; var to = _general.At - _fountain.At; to.y = 0f; if (to.magnitude > _radius + Splash) return;
            // While he comes in or changes he does not feel it: then the water goes on trying.
            if (!_general.CoatOn) return; _general.Douse(Doused); if (_general.CoatOn) return; _soaking = true; Soaked++; Play("douse", _general.At + Vector3.up); S.Once("THE WATER PUTS HIM OUT", "Under the ash he still glows"); S.State.Progress();
        }
        // ---- The standards ----

        public void Plant(Vector3 near)
        {
            if (Done || _standards.Count >= 3) return; var at = QuestBoss.Reachable(Mode, near); var d = 4f; foreach (var m in _spots) { var taken = false; foreach (var s in _standards) if (s && (s.transform.position - m.At).sqrMagnitude < 1f) taken = true; if (!taken && Vector3.Distance(m.At, near) < d) { d = Vector3.Distance(m.At, near); at = m.At; } }
            QuestStandard made = null; made = QuestStandard.Plant(S, at, Zone, () => { _standards.Remove(made); QuestBoss.StandardsUp = _standards.Count; }, Pulled); _standards.Add(made); QuestBoss.StandardsUp = _standards.Count; S.Once("HE PLANTS A BURNING STANDARD", "The dead gather round it", 0.4f, AnnounceKind.Bad);
        }
        /// <summary>Under the first, the third and the fifth lies ammunition: a long fight empties every gun, and it shows that this was right.</summary>
        void Pulled(Vector3 at) { S.State.Progress(); Play("right", at); if (_pulled++ % 2 == 0) Mode.PowerUps.Drop(ZmPowerUp.Resupply, at); } int _pulled;
        void Clear() { foreach (var s in _standards.ToArray()) if (s) s.Out(); _standards.Clear(); QuestBoss.StandardsUp = 0; }

        // ---- The morning after ----

        void Morning()
        {
            Clear(); foreach (var v in Valves) v.Set(false); Dry(); QuestBoss.Quiet = Mode.Events.Hold = false; S.Finish(Step); S.StartCoroutine(Reward());
        }
        IEnumerator Reward()
        {
            var data = GameSettings.Data; var scene = GameSession.Config.scene; if (!data.zmSecrets.Contains(scene)) { data.zmSecrets.Add(scene); GameSettings.Save(); }
            Mode.Undead.ClearAll(); yield return new WaitForSeconds(2.5f); Play2D("dawn"); ZmEra.Ensure().Go(ZmEra.Era.Dawn, 5f); yield return new WaitForSeconds(3.5f);
            GameEvents.Announce("MORNING", "The house remembers you", AnnounceKind.Victory); GameEvents.RaiseMedal(Hero, "keeper", "Keeper of the Fires", (int)Points); Mode.Earn((int)Points, "Secret"); yield return new WaitForSeconds(3f);
            Mode.Perks.GrantForTheNight(); yield return new WaitForSeconds(3f); S.Ember.Give();
        }
        public override void Close() { foreach (var g in _mist) if (g) g.SetActive(false); QuestBoss.Planting -= Plant; QuestBoss.StandardsUp = 0; QuestBoss.Fountain(Vector3.zero, 0f); _general?.Forget(); }
        public override QuestMark Next() => _fountain;
        public override void Solve() { _general?.Withdraw(); _general = null; Morning(); }
    }
}
