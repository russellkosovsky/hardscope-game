using UnityEngine;

namespace Hardscope
{
    /// <summary>A secret of its own beside the large one: found by chance, done in one night, needs nothing from the others. It is only there when the map has its markers.</summary>
    public abstract class SmallSecret
    {
        public const int Points = 250;
        public ZmSecret S { get; internal set; } protected ZombiesMode Mode => S.Mode; protected Actor Hero => S.Mode.Hero;
        /// <summary>The markers without which it stays away.</summary>
        public abstract string[] Needs { get; }
        public bool Found { get; protected set; }
        public abstract void Build();
        public abstract void Tick(float dt, float now);
        public virtual void NewRound() { }
        public virtual void Close() { }
        /// <summary>For tests: as if the player had done it.</summary>
        public abstract void Solve();
        protected float FromHero(Vector3 at) => Vector3.Distance(Hero.transform.position, at);
        protected static void Play(string cue, Vector3 at, float volume = 1f, float pitch = 1f) => Services.Audio.PlayAt("quest/" + cue, at, volume, pitch);
        protected static void Play2D(string cue, float volume = 1f) => Services.Audio.Play2D("quest/" + cue, volume);
        protected void Pay() { Mode.Earn(Points, "Secret"); Play2D("right"); }
    }
}
