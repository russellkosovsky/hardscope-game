using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Hardscope
{
    /// <summary>The pale dog: runs with the hero, goes for whoever comes too near to him, digs something out once a round, and trots home when his time is over. Nobody hurts him, no bullet stops at him, and he is never in the way: he has no body for others to bump into.</summary>
    public class GoodBoy : Actor
    {
        enum Mind { Follow, Hunt, Dig, Home }
        const float Reach = 1.35f, Guards = 11f, Bite = 0.4f, LeastBite = 150f, Every = 0.95f, Fast = 6.8f, DigTime = 2.2f;
        static readonly ZmPowerUp[] Buried = { ZmPowerUp.Resupply, ZmPowerUp.Deathblow, ZmPowerUp.DoublePay, ZmPowerUp.Resupply };
        ZombiesMode _mode; NavMeshAgent _agent; UndeadVisual _body; Mind _mind; ZombieActor _prey; Vector3 _home, _velocity; Action _gone; float _look, _path, _hitAt, _next, _digAt, _digEnds, _lost, _homeSince; bool _sits, _dug; IAudioLoop _pant;
        public int Bites { get; private set; } public int Kills { get; private set; } const int KillPays = 40; public override bool Bodiless => true; public int Finds { get; private set; } public bool Leaving => _mind == Mind.Home;

        public override Vector3 EyePosition => _body && _body.Head ? _body.Head.position : transform.position + Vector3.up * 0.7f;
        public override Vector3 AimDirection => transform.forward; public override Vector3 Velocity => _velocity; public override Vector3 BodyCenter => transform.position + Vector3.up * 0.5f;

        public static GoodBoy Make(ZombiesMode mode, Vector3 at, Quaternion turn, Action gone)
        {
            at = NavMesh.SamplePosition(at, out var h, 2f, NavMesh.AllAreas) ? h.position : mode.HeroGround; var g = new GameObject("Good Boy") { layer = Layers.Actor }; g.transform.SetParent(mode.WorldRoot, false); g.transform.SetPositionAndRotation(at, turn);
            var b = g.AddComponent<GoodBoy>(); b._mode = mode; b._home = at; b._gone = gone; b.DisplayName = "Good Boy"; b.Team = mode.Hero.Team; b.Invulnerable = true; b.ResetHealth(100f); b.Dress();
            foreach (var c in g.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var a = b._agent = g.AddComponent<NavMeshAgent>(); a.radius = 0.3f; a.height = 0.9f; a.speed = Fast; a.acceleration = 24f; a.updateRotation = false; a.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; a.avoidancePriority = 99;
            b._pant = Services.Audio.PlayLoop("quest/boy_pant", at, g.transform, 0.7f); b._digAt = Time.time + 12f; b.Say("boy_bark"); return b;
        }
        /// <summary>His own body, else the hound's in a pale coat.</summary>
        void Dress()
        {
            var own = Resources.Load<GameObject>("Undead_GoodBoy"); var prefab = own ? own : Resources.Load<GameObject>("Undead_Hound");
            if (!prefab) { QuestArt.Block(transform, "Body", PrimitiveType.Capsule, new Vector3(0, 0.45f, 0), new Vector3(0.35f, 0.5f, 0.35f), new Color(0.85f, 0.83f, 0.78f), new Vector3(90, 0, 0)); return; }
            _body = Instantiate(prefab, transform, false).GetComponent<UndeadVisual>(); if (own) return; var p = new MaterialPropertyBlock(); p.SetColor("_BaseColor", new Color(1.6f, 1.55f, 1.45f)); p.SetColor("_EmissionColor", Color.black); foreach (var r in _body.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(p);
        }
        void Say(string cue) => Services.Audio.PlayAt("quest/" + cue, EyePosition, 1f, 1f, transform);

        public void NewRound() { _dug = false; _digAt = Time.time + Random.Range(14f, 24f); }
        public void GoHome() { if (_mind == Mind.Home) return; Up(); _mind = Mind.Home; _homeSince = Time.time; _prey = null; _hitAt = 0f; Say("boy_whine"); }

        void Update()
        {
            var dt = Time.deltaTime; if (dt <= 0f || !_mode || !_mode.Hero) return; if (_mode.Phase != MatchPhase.Playing) { _agent.enabled = false; Show(0f); return; }
            var now = Time.time; var hero = _mode.Hero.transform.position; _velocity = _agent.enabled ? _agent.velocity : Vector3.zero; var from = Vector3.Distance(transform.position, hero);
            if (now > _look) { _look = now + 0.2f; if (_mind is Mind.Follow or Mind.Hunt) Choose(hero); }
            switch (_mind)
            {
                case Mind.Hunt: Hunt(now); break;
                case Mind.Dig: if (now >= _digEnds) Digs(); break;
                case Mind.Home: Go(_home, now, 2.2f); if (Vector3.Distance(transform.position, _home) < 1.1f || now - _homeSince > 25f && !Seen() || now - _homeSince > 60f) { Leave(); return; } break;
                default: Follow(hero, from, now); break;
            }
            // Left behind on another floor or behind a drop: he knows the house better than anybody, and is simply there again.
            _lost = _mind != Mind.Home && from > 22f ? _lost + dt : 0f; if (_lost > 5f && !Seen()) { _lost = 0f; _agent.Warp(_mode.Reachable(hero - Vector3.ProjectOnPlane(_mode.Hero.AimDirection, Vector3.up).normalized * 3f)); }
            Show(_velocity.magnitude); var face = _mind == Mind.Hunt && _prey ? _prey.transform.position - transform.position : _velocity; face.y = 0f; if (face.sqrMagnitude > 0.05f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 480f * dt);
        }
        bool Seen() { var v = Local.View; if (!v) return false; var to = BodyCenter - v.transform.position; return Vector3.Dot(to.normalized, v.transform.forward) > 0.5f && !Physics.Linecast(v.transform.position, BodyCenter, Layers.SightMask, QueryTriggerInteraction.Ignore); }

        /// <summary>Whoever is nearest to the hero, not to him.</summary>
        void Choose(Vector3 hero)
        {
            ZombieActor best = null; var d = Guards; foreach (var z in _mode.Undead.Alive) { if (!z.IsAlive || !z.Inside) continue; var to = z.transform.position - hero; if (Mathf.Abs(to.y) > 2f) continue; var s = to.magnitude + (z == _prey ? -2f : 0f); if (s < d) { d = s; best = z; } }
            if (best && !_prey) { Up(); Say("boy_growl"); } if (best != _prey) _hitAt = 0f; _prey = best; _mind = best ? Mind.Hunt : Mind.Follow;
        }
        void Hunt(float now)
        {
            if (!_prey || !_prey.IsAlive) { _prey = null; _hitAt = 0f; _mind = Mind.Follow; return; }
            var to = _prey.transform.position - transform.position; var far = to.magnitude; if (_body) _body.Watch(_prey.BodyCenter); if (far > (_hitAt > 0f ? 0.8f : Reach)) Go(_prey.transform.position, now, Fast); else _agent.speed = 0f;      // also while he snaps: people do not stand still, nor do the dead who follow them
            if (_hitAt <= 0f) { if (far < Reach && now >= _next) { _next = now + Every; _hitAt = now + Mathf.Min(0.45f, _body ? _body.PlayAttack() : 0.3f); } return; }
            if (now < _hitAt) return; _hitAt = 0f; if (far > Reach + 0.7f) return;
            Bites++; Say("boy_bite"); var prey = _prey; _prey.ApplyDamage(new DamageInfo { Amount = Mathf.Max(LeastBite, _prey.MaxHealth * (_prey.Kind is UndeadKind.Brute or UndeadKind.Detail ? 0.06f : Bite)), Type = DamageType.Melee, Zone = HitZone.Chest, Point = _prey.BodyCenter - Vector3.up * 0.4f, Direction = to.normalized, Normal = -to.normalized, Attacker = this, Force = 70f });
            // He does not take the money: who follows the secret must not be poorer for it.
            if (!prey.IsAlive) { Kills++; _mode.Earn(KillPays, "Good Boy"); }
        }
        void Follow(Vector3 hero, float from, float now)
        {
            if (!_dug && now > _digAt && from < 7f && _mode.HeroUp)
            {
                _dug = true; Up(); _mind = Mind.Dig; _digEnds = now + DigTime; _agent.speed = 0f; if (_agent.isOnNavMesh) _agent.ResetPath(); if (_body) _body.PlayAct("dig", DigTime); Say("boy_dig"); Services.Vfx.Dust(SurfaceType.Dirt, transform.position + transform.forward * 0.5f, Vector3.up, 2.5f); return;
            }
            if (from > 3.2f) { Up(); Go(hero - (hero - transform.position).normalized * 1.8f, now, from > 7f ? Fast : 3.2f); return; }
            if (from > 2.4f) return; _agent.speed = 0f; if (!_sits && _velocity.sqrMagnitude < 0.02f) { _sits = true; if (_body) _body.PlayAct("sit", 0f); } if (_body) _body.Watch(_mode.Hero.EyePosition);
        }
        void Digs() { _mind = Mind.Follow; Finds++; _mode.PowerUps.Drop(Buried[Random.Range(0, Buried.Length)], transform.position + transform.forward * 0.8f); Say("boy_bark"); }
        void Up() { if (!_sits) return; _sits = false; if (_body) _body.PlayAct("up", 0f); }
        void Go(Vector3 to, float now, float speed) { if (!_agent.enabled || !_agent.isOnNavMesh) return; _agent.speed = speed; if (now < _path) return; _path = now + 0.18f; _agent.SetDestination(to); }

        void Show(float speed)
        {
            if (!_body || _sits || _mind == Mind.Dig) return; var g = speed < 2.4f ? UndeadGait.Walk : speed < 4.6f ? UndeadGait.Jog : UndeadGait.Sprint; _body.SetGait(g, speed < 0.05f ? 0f : speed / Mathf.Max(0.2f, _body.GaitSpeed(g)));
        }
        void Leave() { var g = _gone; _gone = null; g?.Invoke(); Destroy(gameObject); }
        protected override void OnDisable() { base.OnDisable(); _pant?.Stop(0.4f); _pant = null; }
        protected override void OnDeath(in KillInfo kill) { }
    }
}
