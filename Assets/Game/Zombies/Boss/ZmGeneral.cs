using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// THE GENERAL burns. His coat of fire swallows every bullet; only water puts it out, and only for a while (Douse, called by the secret when a valve of the fountain bursts over him). In the second part he also plants burning standards that call the dead (Planting: the secret sets them up). In the third the fire has left him: slow, heavy, and open to everything.
    /// He strikes with the sabre, runs at you behind its point, and throws fire to where you stand.
    /// </summary>
    public class ZmGeneral : ZmBoss
    {
        const int Slash = 1, Lunge = 2, Brand = 3, Plant = 4, Slam = 5, Doused = 6, Carries = 5; const float RunSpeed = 11f, RunSeconds = 0.6f, SlamReach = 4.2f; static readonly float[] Thirds = { 0.667f, 0.334f };
        /// <summary>He drives a standard into the ground near this place.</summary>
        public static event Action<Vector3> Planting;
        /// <summary>How many of them burn. Written by whoever sets them up.</summary>
        public static int StandardsUp;
        /// <summary>The middle of the fountain and how far from it he steams, for the look of it. Radius 0: no fountain.</summary>
        public static Vector3 Water; public static float WaterRadius;

        ZmBrand _brand; float _openUntil, _brandAt, _plantAt, _lungeAt, _hitAt, _steamAt, _burntAt; Vector3 _run; bool _cut; int _flags; GameObject _fire; IAudioLoop _roar;

        public override float[] Marks => Thirds;
        /// <summary>The coat is whole or out, nothing between.</summary>
        public override float Shield => CoatOn ? 1f : 0f; protected override ZmHarm With => Doing == Slam ? ZmHarm.Embers : ZmHarm.Sabre;
        public bool CoatOn { get; private set; }
        /// <summary>Seconds he is still open.</summary>
        public float OpenFor => Part > 2 ? float.PositiveInfinity : CoatOn ? 0f : Mathf.Max(0f, _openUntil - Time.time);
        protected override string EnterCue => WhCues.GeneralComes; protected override string PartCue => Part > 2 ? WhCues.GeneralBurnt : WhCues.GeneralPart; protected override string DeathCue => WhCues.GeneralDeath; protected override string VoiceCue => WhCues.GeneralVoice; protected override string StepCue => WhCues.GeneralStep; protected override string ComesWith => "boss/embers_in";
        protected override (float, float) Enters => (3f, 4.4f); protected override (string, float, float) Changes => Part > 2 ? ("burnout", 2.5f, 4.6f) : ("slam", 1.1f, 2.3f); protected override bool Answers => true;

        protected override void Ready()
        {
            if (!_brand) _brand = ZmBrand.Create(this, Mode); Turn = 135f; Stop = 2.3f; var now = Time.time; _brandAt = now + 4f; _lungeAt = now + 2f; _plantAt = now + 3f; Dress(now);
        }
        void Dress(float now) { if (Part > 2) { Coat(false); _burntAt = now + 2f; Speed = 1.7f; Turn = 95f; } else if (_openUntil <= now) { Coat(true); Visual.SetStance("fire"); Speed = Part > 1 ? 2.8f : 2.5f; } }
        void Coat(bool on)
        {
            CoatOn = on; if (on && !_fire) { _fire = Services.Vfx.Play("boss/coat", BodyCenter, transform.rotation, Visual.transform); _roar = Services.Audio.PlayLoop(WhCues.GeneralFire, BodyCenter, transform); }
            else if (!on) { if (_fire) { _fire.transform.SetParent(null); _fire.SetActive(false); } _fire = null; _roar?.Stop(0.3f); _roar = null; }
        }

        /// <summary>Water over him: the coat is out for so long, whatever he was doing. Nothing happens in the third part, nor while he comes or changes.</summary>
        public void Douse(float seconds)
        {
            if (Part > 2 || Proof) return; var now = Time.time; _openUntil = now + seconds; Coat(false); Visual.SetStance("wet"); Speed = 1.4f; Services.Vfx.Play("boss/douse", BodyCenter, Quaternion.identity); Services.Audio.PlayAt(WhCues.GeneralDoused, BodyCenter, 1f, 1f, transform); Reel(Doused, "douse", 1.7f);
        }

        /// <summary>He has five standards with him, no more: whoever pulls out every one comes to an end with it.</summary>
        protected override void OnPart() { _flags = Carries; _openUntil = 0f; Dress(Time.time); _plantAt = Time.time + 2.5f; }
        protected override void OnGone() { Coat(false); _openUntil = 0f; if (_brand) _brand.Clear(); }

        protected override void Always(float dt, float now)
        {
            _brand.Tick(now); if (_burntAt > 0f && now >= _burntAt) { _burntAt = 0f; Visual.SetStance("burnt"); } if (!Mode.HeroUp && _openUntil > now) _openUntil += dt;      // his weak moment waits for whoever is down
            if (Part < 3 && !CoatOn && now >= _openUntil && State is Mind.Fighting or Mind.Waiting) { Services.Audio.PlayAt(WhCues.GeneralRelight, BodyCenter, 1f, 1f, transform); Services.Vfx.Play("boss/embers_in", transform.position, transform.rotation); Dress(now); }
            if (WaterRadius > 0f && CoatOn && now >= _steamAt) { var d = transform.position - Water; d.y = 0f; if (d.magnitude < WaterRadius) { _steamAt = now + 1.4f; Services.Vfx.Play("boss/steam", BodyCenter, Quaternion.identity, transform); Services.Audio.PlayAt(WhCues.GeneralSteam, BodyCenter, 0.8f, 1f, transform); } else _steamAt = now + 0.25f; }
        }

        protected override void Choose(float now)
        {
            var level = Mathf.Abs(Hero.transform.position.y - transform.position.y) < 1.8f + Mode.HeroPerch;
            if (Part == 2 && now >= _plantAt && StandardsUp < 3 && _flags > 0 && Planting != null && Far > 3f) { _flags--; _plantAt = now + 19f; Warn(Plant, "plant", 1.2f, 1.1f, 0.4f, null); }
            else if (level && Sees && Far < 3.1f + Mode.HeroPerch) { if (Part > 2 && UnityEngine.Random.value < 0.45f) Warn(Slam, "slam", 1.1f, 1.3f, 1.2f, WhCues.GeneralWarn); else Warn(Slash, "slash", Part > 2 ? 1.05f : 0.9f, 1f, Part > 2 ? 1.2f : 0.9f, WhCues.GeneralWarn); }
            else if (level && Sees && Part < 3 && now >= _lungeAt && Far is > 4.2f and < 9f && !NavMeshBlocks()) { _lungeAt = now + (Part > 1 ? 6.5f : 8.5f); _cut = false; Warn(Lunge, "lunge", 1f, RunSeconds + 0.9f, 0.9f, WhCues.GeneralWarn); }
            else if (now >= _brandAt && Far is > 4f and < 32f && Sees) { _brandAt = now + (Part > 2 ? 5f : Part > 1 ? 7f : 8f); Warn(Brand, "brand", 0.9f, 0.9f, 0.7f, WhCues.GeneralWarn); }
        }
        bool NavMeshBlocks() => Agent.enabled && UnityEngine.AI.NavMesh.Raycast(transform.position, transform.position + To.normalized * Mathf.Min(6f, Far), out _, UnityEngine.AI.NavMesh.AllAreas);

        protected override void During(float dt, float now)
        {
            if (Doing == Doused) return; var left = FallsAt - now; if (!Fallen && left > 0.3f) Face(To, dt, 1.3f); if (Doing != Lunge || !Fallen || now > FallsAt + RunSeconds) return;
            // Straight on, whatever happens: who steps aside is safe.
            Glide(_run * (RunSpeed * dt), dt); if (!_cut && Covers(Hero.transform.position, 1.7f, 80f) && Strike(1.7f, 80f, BossRules.Blow, 160f)) _cut = true;
        }

        protected override void Falls(float now)
        {
            switch (Doing)
            {
                case Slash: Services.Audio.PlayAt(WhCues.GeneralSabre, BodyCenter); Services.Vfx.Play("boss/slash", transform.position + Vector3.up * 1.3f, transform.rotation); Strike(3.2f, 58f, Part > 2 ? BossRules.Hard : BossRules.Blow); break;
                case Lunge: _run = transform.forward; Services.Audio.PlayAt(WhCues.GeneralLunge, BodyCenter, 1f, 1f, transform); break;
                case Brand: Services.Audio.PlayAt(WhCues.GeneralBrand, BodyCenter); _brand.Throw(transform.TransformPoint(-0.5f, 1.9f, 0.6f), Hero.transform.position); break;
                case Plant: Services.Audio.PlayAt(WhCues.StandardPlant, transform.position); Services.Vfx.Shake(transform.position, 0.5f, 18f); Planting?.Invoke(transform.position + transform.forward * 0.65f); break;
                case Slam: Services.Audio.PlayAt(WhCues.GeneralSlam, transform.position); Services.Vfx.Play("boss/ember_wave", transform.position, transform.rotation); Services.Vfx.Shake(transform.position, 1f, 20f); Strike(SlamReach, 180f, BossRules.Hard); break;
            }
        }

        /// <summary>The coat takes everything but the Nuke. It shows and sounds so that nobody goes on shooting for long.</summary>
        protected override bool Guards(in DamageInfo d, float amount, ref SurfaceType skin)
        {
            if (!CoatOn || (d.Flags & ShotFlags.Ash) != 0) return false; skin = SurfaceType.Fabric; var now = Time.time; if (now < _hitAt + 0.06f) return true; _hitAt = now; Services.Audio.PlayAt(WhCues.GeneralDeflect, d.Point, 0.9f); Services.Vfx.Play("boss/coat_hit", d.Point, Quaternion.LookRotation(d.Normal == Vector3.zero ? transform.forward : d.Normal)); return true;
        }
        protected override float Weakness(in DamageInfo d) => d.Type == DamageType.Fire && (d.Flags & ShotFlags.Ash) == 0 ? 0.5f : 1f;

        public override bool Threatens(Vector3 p) => _brand && _brand.Threatens(p) || Doing == Lunge && Time.time < FallsAt + RunSeconds && Covers(p, 9f, 16f) || !Fallen && Doing switch { Slash => Covers(p, 3.7f, 66f), Slam => Covers(p, SlamReach + 0.5f, 180f), _ => false };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clear() { Planting = null; StandardsUp = 0; Water = Vector3.zero; WaterRadius = 0f; }
    }
}
