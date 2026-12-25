using UnityEngine;

namespace Hardscope
{
    /// <summary>Good Boy, the friendly dog of the White House: skeleton and gait of the hound, a pale coat, no embers. He sits, lies down and digs, and looks at people without showing his teeth.</summary>
    public class DogBody : HoundBody
    {
        float _until = -1f; string _does = "";
        protected override bool Snarls => false;
        protected override Color Coat(System.Random r) => Color.white;

        /// <summary>"sit", "lie", "dig": for so many seconds, or until told otherwise (0). "up" ends it.</summary>
        public override bool PlayAct(string act, float seconds)
        {
            if (IsDead) return false; if (act == "up") { if (_does != "") Up(); return true; } var i = act is "sit" or "lie" or "dig" ? Clips.Find(act) : -1; if (i < 0) return false;
            _does = act; _until = seconds > 0f ? Time.time + seconds : float.MaxValue; Player.Play(i, false, 1f, 0.45f, true, false, act == "dig" ? 0.25f : 0.55f); return true;
        }
        void Up() { Player.Release(false, _does == "dig" ? 0.25f : 0.5f); _does = ""; }
        public override void StopActions() { base.StopActions(); _does = ""; }
        protected override void Update() { base.Update(); if (_does != "" && Time.time > _until) Up(); }
    }
}
