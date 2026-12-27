using UnityEngine;

namespace Hardscope
{
    /// <summary>The place beside a friend who is down: whoever holds the use key there for a while helps them up. One for each person, awake only while they lie there; alone there is none.</summary>
    public class ZmLift : ZmUsable
    {
        ZmPerson _who; BoxCollider _area; string _help;
        public ZmPerson Who => _who;
        public static ZmLift Create(ZmPerson who, Transform root)
        {
            var g = new GameObject("Lift " + who.Actor.DisplayName); g.transform.SetParent(root, false); var l = g.AddComponent<ZmLift>(); l._who = who; l._area = l.UseArea(new Vector3(0f, 0.6f, 0f), new Vector3(2.2f, 1.6f, 2.2f)); l._area.enabled = false; l._help = "Hold to help " + who.Actor.DisplayName + " up"; return l;
        }
        bool Needed => _who.Actor && _who.Down && _who.Lifted < 1f && !_who.Wind;
        public override float HoldSeconds => ZmRules.LiftSeconds;
        public override string Prompt(Actor user) => Needed && Mode.Who(user) is var by && by != _who && by.Up ? _help : null;
        /// <summary>The three seconds are counted by the host while the key is held, not by the key.</summary>
        public override void Interact(Actor user) => _keep = Time.time + 1f;
        protected override void Ask(IZmWire w) => _keep = Time.time + 1f;
        /// <summary>The key has done its three seconds. The host may be a moment behind: the hand stays until it says so.</summary>
        float _keep; bool _holds;
        /// <summary>My own hand: holding the key at this very place, by what the screen shows.</summary>
        void Hold(bool on) { if (_holds == on) return; _holds = on; if (Online.Guest && Mode.Wire is { } w) w.Lift(_who, on); else Mode.Lift(_who, Mode.Me, on); }
        void OnDisable() { if (Mode) Hold(false); }
        void Update()
        {
            if (!_who.Actor || !Mode || !Mode.People.Contains(_who)) { Destroy(gameObject); return; }
            transform.position = _who.Actor.transform.position; var on = Needed; if (_area.enabled != on) _area.enabled = on; Hold(on && _who != Mode.Me && (Time.time < _keep || ReferenceEquals(HudState.Prompt, _help) && HudState.PromptHold > 0f));
        }
    }
}
