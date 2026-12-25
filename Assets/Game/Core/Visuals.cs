using UnityEngine;

namespace Hardscope
{
    /// <summary>A soldier's body: animation, weapon in hand, hitboxes, ragdoll. Built by the characters module (Resources/Soldier), driven by bots.</summary>
    public abstract class SoldierVisual : MonoBehaviour
    {
        public abstract Transform Head { get; }
        public abstract Transform Muzzle { get; }
        /// <summary>Skin for the team plus a variant (0..n) so squads are not clones.</summary>
        public abstract void SetSkin(Team team, int variant);
        public abstract void SetWeapon(WeaponDef weapon, bool upgraded = false);
        /// <summary>Call every frame with world velocity and stance. The body handles blending, foot planting and lean.</summary>
        public abstract void SetLocomotion(Vector3 worldVelocity, bool grounded, Stance stance, bool sprinting, bool sliding);
        /// <summary>World aim direction and how far the weapon is up (0 = hip/ready, 1 = on target).</summary>
        public abstract void SetAim(Vector3 worldDirection, float aimWeight);
        public abstract void PlayFire();
        public abstract void PlayReload(float seconds);
        public abstract void PlayMelee();
        /// <summary>The same at somebody: the body lunges at him, so that the blow ends where he is. The owner stays where he stands. Null: a blow in the air.</summary>
        public virtual void PlayMelee(Actor at) => PlayMelee();
        public abstract void PlayThrow();
        public abstract void PlayHit(in DamageInfo info);
        /// <summary>He pulls himself up an edge: from where the feet leave the ground to where they will stand, in this many seconds. The owner moves him meanwhile, as ever.</summary>
        public virtual void PlayClimb(Vector3 from, Vector3 to, float seconds) { }
        /// <summary>Hands the body to physics with the killing impulse. The body fades out and is recycled by the owner.</summary>
        public abstract void Die(in KillInfo kill);
        public abstract void Revive();
        public abstract void SetVisible(bool visible);
    }

    public enum UndeadGait { Shamble, Walk, Jog, Sprint, Crawl }
    /// <summary>Walker, Hound and Brute live everywhere. The White House adds three that come with their part of the house (Detail: armoured, Burster: gas, Wailer: screams the lights out) and three bosses with a health bar (Butler, Gardener, General). New kinds only at the end: prefabs keep the number.</summary>
    public enum UndeadKind { Walker, Hound, Brute, Detail, Burster, Wailer, Butler, Gardener, General }

    /// <summary>Moments that only some kinds have. Detail: ArmourBreaks. Burster: Swell (about to burst), Burst. Wailer: BreatheIn, Scream, Choke (hit in the middle of the breath). Bosses add theirs at the end.</summary>
    public enum UndeadAct { ArmourBreaks, Swell, Burst, BreatheIn, Scream, Choke }

    /// <summary>An undead body. Same idea as SoldierVisual. Prefabs at Resources/Undead_Walker, Undead_Hound, Undead_Brute.</summary>
    public abstract class UndeadVisual : MonoBehaviour
    {
        public abstract UndeadKind Kind { get; }
        public abstract Transform Head { get; }
        /// <summary>Random look from a seed: body, clothes, wounds, size.</summary>
        public abstract void Randomize(int seed);
        /// <summary>The same out of one wardrobe, the clothes that belong to a part of the map: "gala", "garden", "staff", "hazmat", "night". "gala/Dead_Waiter": just this one out of it. Null or unknown: any.</summary>
        public virtual void Randomize(int seed, string clothes) => Randomize(seed);
        /// <summary>Shows such a moment; seconds = how long the mode gives it. A body without it shows nothing, the rules do not wait for it.</summary>
        public virtual void Act(UndeadAct act, float seconds) { }
        /// <summary>How much of its armour is left, 1 to 0. Pieces come off on the way down; ArmourBreaks throws off the rest.</summary>
        public virtual void ArmourLeft(float share) { }
        /// <summary>The light in its eyes flares up and sinks again, in so many seconds: something has called it.</summary>
        public virtual void Flare(float seconds) { }
        /// <summary>In this life it serves: a white cloth over the left forearm, which it holds before it as a waiter does. A body without arms for that shows nothing.</summary>
        public virtual void Serve() { }
        /// <summary>White with cold, or thawed. A body without it shows nothing.</summary>
        public virtual void SetFrost(bool on) { }
        /// <summary>Metres per second this gait covers at natural playback; the AI moves at this speed so feet do not slide.</summary>
        public abstract float GaitSpeed(UndeadGait gait);
        public abstract void SetGait(UndeadGait gait, float speedScale = 1f);
        /// <summary>Keeps its eyes on this point of the world. Say it again every tick for as long as it should.</summary>
        public virtual void Watch(Vector3 point) { }
        /// <summary>Returns the seconds until the hit frame.</summary>
        public abstract float PlayAttack();
        /// <summary>Returns the length in seconds.</summary>
        public abstract float PlayTearBoard();
        public abstract float PlayClimb();
        public abstract float PlayRise();
        /// <summary>Where the ground opens for PlayRise, and what it comes through.</summary>
        public virtual Vector3 Hole => transform.position;
        [System.NonSerialized] public SurfaceType Through = SurfaceType.Dirt;
        /// <summary>Climbs over a sill: the middle of its upper edge, the way in, how thick the wall is, how high the ground is outside and inside. The owner carries it across meanwhile.</summary>
        public virtual float PlayClimb(Vector3 sill, Vector3 way, float thick, float outside, float inside) => PlayClimb();
        /// <summary>For this frame both wrists go there: which way the fingers point, where the backs of the hands look, and how much of it (0 to 1).</summary>
        public virtual void Hold(Vector3 left, Vector3 right, Vector3 fingers, Vector3 back, float weight) { }
        /// <summary>A leg has just gone: it leaves whatever it was doing and goes down on its belly. Returns the seconds until it lies there and can crawl.</summary>
        public virtual float PlayFall() => 0f;
        /// <summary>It has been put somewhere else: what it was in the middle of (climbing out of the ground, a blow) ends at once.</summary>
        public virtual void StopActions() { }
        /// <summary>Bosses: a move of its own by name (the list is in Zombies/Boss/ZmBoss.cs). Its hit frame falls exactly so many seconds from now, however long the clip is. False: it has no such move, and the owner takes PlayAttack.</summary>
        public virtual bool PlayAct(string act, float seconds) => false;
        /// <summary>Bosses: how it carries itself between two moves, until told otherwise (guard, open, fire, wet, burnt; empty = as usual).</summary>
        public virtual void SetStance(string stance) { }
        /// <summary>Bosses: a thing it carries, by name (tray, shears, sack, sabre), so that it can be hidden or thrown. Null: it has none.</summary>
        public virtual Transform Part(string name) => null;
        public abstract void PlayHit(in DamageInfo info);
        /// <summary>Removes a limb or the head with gore. Returns false if already gone.</summary>
        public abstract bool Dismember(HitZone zone, in DamageInfo info);
        public abstract bool LegsGone { get; }
        public abstract void SetBurning(bool on);
        public abstract void Die(in KillInfo kill);
        public abstract void Revive();
    }
}
