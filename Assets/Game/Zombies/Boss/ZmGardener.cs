using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// THE GARDENER owns the ground. His shears reach far and take their time, he turns slowly: go round him, the sack on his back is soft. When he rams the shears into the ground roots break out where you stood a moment ago, again and again; he stands bent over them meanwhile and is easy to hit.
    /// From the second part on the ground also tears open in a line from him to you, in the third he gives the roots less time.
    /// The second time he comes he also grows a hedge behind you that cuts the room for seven seconds; there is always a way round. The third time hounds crawl out of his sack whenever he changes.
    /// </summary>
    public class ZmGardener : ZmBoss
    {
        const int Shears = 1, Volley = 2, Furrow = 3, Hedge = 4; static readonly float[] Thirds = { 0.65f, 0.32f };
        ZmRoots _roots; float _rootsAt, _furrowAt, _hedgeAt, _nextRoot; int _left; IAudioLoop _drag;

        public ZmRoots Roots => _roots;
        public override float[] Marks => Thirds;
        public override float Shield => 0f; protected override ZmHarm With => ZmHarm.Shears;
        protected override string EnterCue => WhCues.GardenerComes; protected override string PartCue => WhCues.GardenerPart; protected override string DeathCue => WhCues.GardenerDeath; protected override string VoiceCue => WhCues.GardenerVoice; protected override string StepCue => WhCues.GardenerStep; protected override string ComesWith => "boss/earth";
        protected override (float, float) Enters => (2.4f, 3.45f); protected override bool Answers => true;

        protected override void Ready()
        {
            if (!_roots) _roots = ZmRoots.Create(this, Mode); Pace(); Turn = 78f; Stop = 2.4f; _rootsAt = Time.time + 2f; _furrowAt = Time.time + 6f; _hedgeAt = Time.time + 5f; _left = 0; _drag?.Stop(); _drag = Services.Audio.PlayLoop(WhCues.GardenerDrag, transform.position, transform, 0f);
        }
        void Pace() => Speed = Part switch { 1 => 1.8f, 2 => 2.1f, _ => 2.6f };
        protected override void OnPart()
        {
            Pace(); if (Visit < 3) return;
            for (var i = 0; i < 2; i++) { var z = Mode.Undead.Spawn(UndeadKind.Hound, Mode.HealthOf(UndeadKind.Hound), UndeadGait.Sprint); if (!z) return; var at = transform.TransformPoint(i - 0.5f, 0f, -1.4f); z.HuntFrom(UnityEngine.AI.NavMesh.SamplePosition(at, out var h, 2f, UnityEngine.AI.NavMesh.AllAreas) ? h.position : transform.position); Services.Vfx.Play("boss/earth", z.transform.position, Quaternion.identity, null, 0.6f); }
        }
        protected override void OnGone() { _drag?.Stop(0.4f); _drag = null; if (_roots) _roots.Clear(Slain); }
        protected override void Cancel() { base.Cancel(); _left = 0; }
        protected override void Always(float dt, float now) { _roots.Tick(now); _drag?.Set(Mathf.Clamp01(Velocity.magnitude / 1.2f) * 0.8f, 1f); }

        protected override void Choose(float now)
        {
            var level = Mathf.Abs(Hero.transform.position.y - transform.position.y) < 1.8f + Mode.HeroPerch;
            if (level && Sees && Covers(Hero.transform.position, 3.3f + Mode.HeroPerch, 45f)) Warn(Shears, "shears", 1f, 1f, Part > 2 ? 0.7f : 1f, WhCues.GardenerWarn);
            else if (Part > 1 && level && Sees && now >= _furrowAt && Far is > 3.5f and < 15f && Vector3.Dot(transform.forward, To) > 0.9f * Far) { _furrowAt = now + (Part > 2 ? 6.5f : 9f); Warn(Furrow, "furrow", 1.1f, 1.2f, 1f, WhCues.GardenerWarn); }
            else if (Visit > 1 && level && Sees && now >= _hedgeAt && Far is > 3f and < 14f) { _hedgeAt = now + 17f; Warn(Hedge, "roots", 1f, 1.2f, 0.2f, WhCues.GardenerWarn); }
            else if (Far is > 2.6f and < 30f && now >= _rootsAt) { _rootsAt = now + (Part > 2 ? 6f : 7f); Warn(Volley, "roots", 1f, 2.6f, 0.7f, WhCues.GardenerWarn); }
        }

        protected override void During(float dt, float now)
        {
            var left = FallsAt - now; if (!Fallen && left > 0.35f) Face(To, dt, Doing == Shears ? 0.8f : 1.2f); if (Doing != Volley || !Fallen || _left <= 0 || now < _nextRoot) return;
            _left--; _nextRoot = now + (Part > 2 ? 0.48f : 0.6f); _roots.Grow(Hero.transform.position, Part > 2 ? 0.85f : 1f, 1.25f); Longer(now + 1.2f);
        }

        protected override void Falls(float now)
        {
            switch (Doing)
            {
                case Shears: Services.Audio.PlayAt(WhCues.GardenerShears, BodyCenter); Strike(3.6f, 42f, BossRules.Blow); break;
                case Volley: Ram(WhCues.GardenerGround); _left = Part + 2; _nextRoot = now; break;
                case Hedge: Ram("wh/gardener_hedge"); _roots.Hedge(Hero.transform.position, To.normalized); break;
                case Furrow: Ram(WhCues.GardenerFurrow); for (var i = 0; i < 12; i++) _roots.Grow(transform.position + transform.forward * (1.8f + i * 1.15f), 0.15f + i * 0.085f, 1f); break;
            }
        }
        void Ram(string cue) { Services.Audio.PlayAt(cue, transform.position); Services.Vfx.Play("boss/slam", transform.position + transform.forward * 0.9f, transform.rotation); Services.Vfx.Shake(transform.position, 0.6f, 18f); }

        /// <summary>The sack on his back.</summary>
        protected override float Weakness(in DamageInfo d) { var way = d.Direction; way.y = 0f; return way.sqrMagnitude > 0.01f && Vector3.Dot(way.normalized, transform.forward) > 0.5f ? 1.5f : 1f; }

        public override bool Threatens(Vector3 p) => _roots && _roots.Threatens(p) || !Fallen && Doing switch { Shears => Covers(p, 4f, 50f), Furrow => Covers(p, 16f, 9f), _ => false };
    }
}
