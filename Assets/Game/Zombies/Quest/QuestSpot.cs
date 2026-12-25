using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A place where a hand can do something. The words say what the hand does, never what it is good for.</summary>
    public class QuestSpot : ZmUsable
    {
        Func<string> _say; Action _do; float _hold; bool _repeat;
        /// <summary>centre and size in the space of the thing it belongs to. hold: seconds, 0 = a press. repeat: goes on while held.</summary>
        public static QuestSpot On(Transform thing, string name, Vector3 centre, Vector3 size, Func<string> say, Action use, float hold = 0f, bool repeat = false)
        {
            var g = new GameObject(name); g.transform.SetParent(thing, false); var s = g.AddComponent<QuestSpot>(); s._say = say; s._do = use; s._hold = hold; s._repeat = repeat; s.UseArea(centre, size); return s;
        }
        public Vector3 Middle => transform.TransformPoint(GetComponent<BoxCollider>().center);
        public override string Prompt(Actor user) => Mode && Mode.Phase == MatchPhase.Playing ? _say() : null;
        public override float HoldSeconds => _hold; public override bool RepeatWhileHeld => _repeat;
        public override void Interact(Actor user) { if (!string.IsNullOrEmpty(Prompt(user))) _do(); }
    }
}
