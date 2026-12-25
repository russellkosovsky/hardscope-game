using UnityEngine;

namespace Hardscope
{
    /// <summary>Where a thing of the secret stands. Origin at its back edge on the floor (or on what it stands on), +Z to whoever uses it. True when the map has it; else a place nearby was found for it.</summary>
    public sealed class QuestMark
    {
        public string Id; public Vector3 At; public Quaternion Turn; public Vector3 Size; public float Radius; public string Zone, Param; public Transform Of; public bool Real => Of;
        public Vector3 Out => Turn * Vector3.forward;
        public Vector3 Point(float x, float y, float z) => At + Turn * new Vector3(x, y, z);
    }

    /// <summary>One of the seven steps: what stands there from the start, what changes when it can be done, and what is right.</summary>
    public abstract class SecretPart
    {
        public ZmSecret S { get; internal set; }
        protected ZombiesMode Mode => S.Mode; protected Actor Hero => S.Mode.Hero; protected SecretPlan Plan => S.Plan;
        public abstract SecretStep Step { get; }
        public bool Begun { get; internal set; }
        public bool Done => S.State.Done(Step);
        /// <summary>Puts its things into the world, when the night begins.</summary>
        public virtual void Build() { }
        /// <summary>From now on it can be done: something changes that people who pass can see or hear.</summary>
        public virtual void Begin() { }
        /// <summary>Every frame once it has begun, also when it is done.</summary>
        public virtual void Tick(float dt, float now) { }
        /// <summary>The hero has been knocked down, but gets up again.</summary>
        public virtual void HeroDown() { }
        public virtual void NewRound() { }
        public virtual void Close() { }
        /// <summary>The thing that somebody who is stuck should look at next. For the flickering lamps and the portrait.</summary>
        public abstract QuestMark Next();
        /// <summary>Everything that can be done right now: near each of them the lamps flicker. More than Next where a step has several places.</summary>
        public virtual void Nearby(System.Collections.Generic.List<QuestMark> to) { var n = Next(); if (n != null) to.Add(n); }
        /// <summary>For tests: as if the player had done it all. Must leave the world as the real way would.</summary>
        public abstract void Solve();

        protected float FromHero(Vector3 at) => Vector3.Distance(Hero.transform.position, at);
        protected static void Play(string cue, Vector3 at, float volume = 1f, float pitch = 1f) => Services.Audio.PlayAt("quest/" + cue, at, volume, pitch);
        protected static void Play2D(string cue, float volume = 1f, float pitch = 1f) => Services.Audio.Play2D("quest/" + cue, volume, pitch);
    }
}
