using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A boss as the secret sees him: he comes, and at some time he is gone, whatever the reason. Nothing here can hang on him.</summary>
    public sealed class QuestBoss
    {
        readonly ZmBoss _boss; Vector3 _last; float _health; public bool Gone { get; private set; } public bool Slain { get; private set; }
        /// <summary>Where he fell, or was last seen.</summary>
        public Vector3 Fell => _last;
        public Vector3 At => !Gone && _boss ? _boss.transform.position : _last; public float Health => !Gone && _boss ? _boss.Health : _health; public bool CoatOn => !Gone && _boss is ZmGeneral { CoatOn: true }; public int Part => _boss ? _boss.Part : 1; public Transform Body => !Gone && _boss ? _boss.transform : null;
        QuestBoss(ZmBoss b) { _boss = b; _last = b.transform.position; b.Gone += Left; }
        void Left(ZmBoss b) { b.Gone -= Left; Gone = true; Slain = b.Slain; _health = b.Health; _last = b.Slain ? b.Fell : b.transform.position; }

        /// <summary>The General drives a standard into the ground near this point.</summary>
        public static event Action<Vector3> Planting { add => ZmGeneral.Planting += value; remove => ZmGeneral.Planting -= value; }
        public static int StandardsUp { set => ZmGeneral.StandardsUp = value; }
        /// <summary>He steams near the water: that is the hint how to put him out.</summary>
        public static void Fountain(Vector3 at, float radius) { ZmGeneral.Water = at; ZmGeneral.WaterRadius = radius; }
        /// <summary>The secret has its own plans: nobody comes by himself.</summary>
        public static bool Quiet { set => ZmBosses.Quiet = value; }
        /// <summary>Somebody else is here: only one at a time.</summary>
        public static bool Busy => ZmBosses.Here;

        /// <summary>Null when another one is here. If he himself already walks the house, it is he.</summary>
        public static QuestBoss Call(string id, Vector3 at, Quaternion facing, float health = 0f)
        {
            var here = ZmBosses.Here; if (here && here.State != ZmBoss.Mind.Dead && string.Equals(here.Kind.ToString(), id, StringComparison.OrdinalIgnoreCase)) return new QuestBoss(here); var b = ZmBosses.Summon(id, at, facing, health); return b ? new QuestBoss(b) : null;
        }
        public void Douse(float seconds) { if (!Gone && _boss is ZmGeneral g) g.Douse(seconds); }
        public void Withdraw() { if (!Gone && _boss) _boss.Withdraw(); }
        public void Forget() { if (!Gone && _boss) _boss.Gone -= Left; }
        /// <summary>The nearest place to this where the hero can go.</summary>
        public static Vector3 Reachable(ZombiesMode mode, Vector3 at) => mode.Reachable(at);
    }
}
