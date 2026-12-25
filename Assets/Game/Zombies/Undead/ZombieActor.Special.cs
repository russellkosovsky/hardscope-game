using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// The three that come with a part of the White House. Each is heard before it is seen and has one plain weakness.
    /// Detail: a big man in body armour, never runs; his body is shut until the vest breaks, his head is open. Burster: swells near the player and bursts, or bursts where he is shot; his gas takes the dead as well. Wailer: keeps away, breathes in, screams; any hit in that breath stops her.
    /// </summary>
    public partial class ZombieActor
    {
        /// <summary>Goal of the hunt instead of the player, unless they are within 3.5 m: a brazier to put out, say. He strikes at it, see UndeadDirector.LureStruck.</summary>
        public Transform Lure;
        /// <summary>Called by a boss or a quest on top of the round: when he gets lost the call is owed another one, not the round.</summary>
        public bool Extra;
        public bool Special => Kind is UndeadKind.Detail or UndeadKind.Burster or UndeadKind.Wailer;
        /// <summary>He died the way he is best killed: a head for the Detail, the middle of the breath for the Wailer.</summary>
        public bool Clean { get; private set; }
        public bool Armoured => Kind == UndeadKind.Detail && _vest > 0f;
        /// <summary>Seen from near enough by somebody who looked: the first meeting has begun.</summary>
        public bool Met { get; private set; }

        const float LureKeep = 3.5f;
        float _vest, _nextWail, _wailFrom, _runsUntil, _paced, _nextGood; bool _breathes; UndeadGait _own; IAudioLoop _hiss; Transform _atLure; Vector3 _spot;

        void BeginSpecial(float health, UndeadGait gait, float now)
        {
            _own = gait; _runsUntil = _paced = _nextGood = 0f; _breathes = Clean = Met = false; _atLure = null; _vest = Kind == UndeadKind.Detail ? health * ZmRules.VestHolds : 0f; _nextWail = now + 4f; if (!Special) return;
            _nextVoice = now + 0.4f; if (Kind == UndeadKind.Burster) _hiss = Services.Audio.PlayLoop(WhCues.BursterHiss, BodyCenter, transform);
        }
        void Quiet() { _hiss?.Stop(0.1f); _hiss = null; }

        /// <summary>Metres a second he wants: the special ones have a pace of their own.</summary>
        float Wanted(UndeadGait g) => Kind switch { UndeadKind.Walker => ZmRules.Speed(g), UndeadKind.Detail => ZmRules.DetailSpeed, UndeadKind.Burster => ZmRules.BursterSpeed, UndeadKind.Wailer when g == UndeadGait.Walk => ZmRules.WailerSpeed, _ => _natural };

        /// <summary>The scream: whoever has legs runs for a while, then falls back into his own gait.</summary>
        public void Frenzy(float seconds)
        {
            if (Kind != UndeadKind.Walker || Crawling || !IsAlive) return; if (_runsUntil <= 0f && Gait != UndeadGait.Sprint) SetGait(Gait == UndeadGait.Jog ? UndeadGait.Sprint : UndeadGait.Jog); _runsUntil = Time.time + seconds;
        }

        void TickSpecial(float now)
        {
            if (_runsUntil > 0f && now > _runsUntil) { _runsUntil = 0f; if (!Crawling && Gait != _own) SetGait(_own); }
            if (!Special) return;
            if (!Met && Local.View && (now >= _nextGood)) { _nextGood = now + 0.3f; var to = EyePosition - Local.View.transform.position; Met = to.sqrMagnitude < 400f && Vector3.Dot(to.normalized, Local.View.transform.forward) > 0.7f && !Physics.Linecast(Local.View.transform.position, EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore); }
            if (Kind == UndeadKind.Detail && _agent.enabled) { _paced += _velocity.magnitude * Time.deltaTime; if (_paced > 0.95f) { _paced = 0f; Services.Audio.PlayAt(WhCues.DetailStep, transform.position, 1f, _pitch); } }
        }

        // ---- Detail ----

        /// <summary>What comes through to him. The head is open from the start.</summary>
        float Vest(in DamageInfo d, float a)
        {
            if (_vest <= 0f || d.Zone is HitZone.Head or HitZone.Neck || d.Type is DamageType.Fire or DamageType.Electric or DamageType.Gas) return a;
            _vest -= a; Services.Audio.PlayAt(WhCues.DetailPlate, d.Point, 0.9f, Random.Range(0.94f, 1.06f)); if (_vest > 0f) { Visual.ArmourLeft(_vest / (MaxHealth * ZmRules.VestHolds)); if (d.Type == DamageType.Bullet) Services.Vfx.Impact(SurfaceType.Metal, d.Point, d.Normal, d.Direction, 0.6f, transform); return a * ZmRules.VestLets; }
            Visual.PlayHit(d); Visual.Act(UndeadAct.ArmourBreaks, 0.6f); Services.Audio.PlayAt(WhCues.DetailBreak, BodyCenter, 1f, 1f, transform); _nextStagger = 0f; Stagger(1.3f, d); if (d.Attacker && d.Attacker == _mode.Hero) _mode.Earn(ZmRules.VestPoints, "Vest"); return a * ZmRules.VestLets;
        }

        // ---- Burster ----

        /// <summary>Near enough: he stops, swells, hisses higher and higher, and is gone in his own gas. Who sees it walks away from it.</summary>
        void Swell(float dt, float now)
        {
            _agent.speed = 0f; _agent.velocity = Vector3.zero; _velocity = Vector3.zero; Show(0f, dt); Face(_mode.Hero.transform.position - transform.position, dt * 0.4f); _hiss?.Set(1f, Mathf.Lerp(1.1f, 1.8f, 1f - (_until - now) / ZmRules.SwellFor));
            if (now >= _until) ApplyDamage(new DamageInfo { Amount = MaxHealth * 10f, Type = DamageType.Gas, Zone = HitZone.Chest, Point = BodyCenter, Direction = Vector3.up, Normal = Vector3.up, Force = 60f });
        }
        void StartSwelling(float now) { State = Mind.Swelling; _until = now + ZmRules.SwellFor; Visual.Act(UndeadAct.Swell, ZmRules.SwellFor); Services.Audio.PlayAt(WhCues.BursterFuse, BodyCenter, 1f, 1f, transform); }

        // ---- Wailer ----

        /// <summary>Stands off, in sight, until it is time to breathe in. False: go on like the others, she sees nobody, or she is the last and comes herself.</summary>
        bool KeepAway(Actor hero, Vector3 to, float d, float dt, float now)
        {
            if (_director.Company(this) == 0) return false;
            var sees = d < ZmRules.WailFar + 4f && !Physics.Linecast(EyePosition, hero.EyePosition, Layers.SightMask, QueryTriggerInteraction.Ignore); if (!sees) { _wailFrom = 0f; return false; }
            StuckFor = 0f; _anchor = transform.position; _anchorAt = _seenAt = now; if (_wailFrom <= 0f) _wailFrom = now;
            if (now >= _nextWail && now > _wailFrom + 2f && _director.TakeWail(now)) { State = Mind.Wailing; _breathes = true; _until = now + ZmRules.BreathFor; _agent.speed = 0f; _agent.velocity = Vector3.zero; Visual.Act(UndeadAct.BreatheIn, ZmRules.BreathFor); Services.Audio.PlayAt(WhCues.WailerBreath, EyePosition, 1f, 1f, Visual.Head); return true; }
            if (d > ZmRules.WailFar) return false;
            // Too near: away from them, as long as there is floor.
            if (d < ZmRules.WailNear) { if (now >= _nextPath && _director.TakePath()) { _nextPath = now + 0.6f; var goal = transform.position + Quaternion.AngleAxis(_fan * 0.5f, Vector3.up) * -to.normalized * 4f; if (NavMesh.Raycast(transform.position, goal, out var edge, NavMesh.AllAreas)) goal = edge.position; _agent.SetDestination(goal); } _agent.speed = _speed; }
            else { _agent.speed = 0f; if (_agent.velocity.sqrMagnitude > 0.01f) _agent.velocity = Vector3.zero; }
            Face(to, dt); return true;
        }
        void Wail(float dt, float now)
        {
            Show(0f, dt); _velocity = Vector3.zero; _agent.speed = 0f; Face(_mode.Hero.transform.position - transform.position, dt * 0.6f); if (now < _until) return;
            if (!_breathes) { State = Mind.Hunting; _nextPath = 0f; return; }
            _breathes = false; _until = now + ZmRules.ScreamFor; _nextWail = now + ZmRules.WailAgain; Visual.Act(UndeadAct.Scream, ZmRules.ScreamFor); Services.Audio.PlayAt(WhCues.WailerScream, EyePosition, 1f, 1f, Visual.Head); _mode.Scream(this);
        }
        /// <summary>Hit in the middle of the breath: it stays in her throat.</summary>
        void Choke(in DamageInfo d)
        {
            _breathes = false; var now = Time.time; _nextWail = now + ZmRules.ChokeFor + ZmRules.WailAgain * 0.7f; _nextStagger = 0f; Stagger(ZmRules.ChokeFor, d); Visual.Act(UndeadAct.Choke, ZmRules.ChokeFor); Services.Audio.PlayAt(WhCues.WailerChoke, EyePosition, 1f, 1f, Visual.Head); if (d.Attacker && d.Attacker == _mode.Hero) _mode.Earn(ZmRules.HushPoints, "Hushed");
        }

        // ---- Being heard ----

        /// <summary>What one hears of them before one sees them. True: they have no other voice now.</summary>
        bool SpeakSpecial(float now)
        {
            if (!Special) return false; if (now < _nextVoice) return true; if (Kind == UndeadKind.Burster || State is Mind.Wailing or Mind.Swelling) { _nextVoice = now + 1f; return true; }
            _nextVoice = now + (Met ? Random.Range(6f, 11f) : Random.Range(3f, 5f)); Services.Audio.PlayAt(Kind == UndeadKind.Detail ? WhCues.DetailRadio : WhCues.WailerHum, EyePosition, 1f, 1f, Visual.Head); return true;
        }
    }
}
