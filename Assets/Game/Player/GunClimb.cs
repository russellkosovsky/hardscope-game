using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How shots push the view, apart from what the hand aims. Degrees, x right, y up. Pure arithmetic, so that tests can fire it.
    /// Mouse and stick: the gun climbs as long as it fires and settles once the next shot is overdue. Pulling against it spends the climb first, so a controlled burst does not end below the target.
    /// Trackpad: the finger that aims is also the finger that presses, and a pressed finger can hardly pull. With help an automatic sends its first three rounds almost to one spot, then climbs to a level of its own (what its pattern adds against how fast it settles) and stays there:
    /// later rounds jolt the view and it comes back before the next. After the burst it returns, less what the finger has done about it, early or late.
    /// </summary>
    public sealed class GunClimb
    {
        /// <summary>Shares of the gun's own kick: in the first round, from the fourth on, and to the side. Settle: how fast the gun finds its level, times its own recovery. Jolt: how much of what does not stay is seen for a moment.</summary>
        public readonly struct Help { public readonly float First, Rest, Side, Settle, Jolt; public Help(float first, float rest, float side, float settle, float jolt) { First = first; Rest = rest; Side = side; Settle = settle; Jolt = jolt; } }
        /// <summary>By the setting: off, normal, strong.</summary>
        public static readonly Help[] Levels = { default, new(0.2f, 0.85f, 0.5f, 0.11f, 0.8f), new(0.15f, 0.65f, 0.3f, 0.16f, 0.8f) };

        /// <summary>What the view shows of it now.</summary>
        public Vector2 Now;
        /// <summary>With help: what is still to come back, and a finger may pull down.</summary>
        public Vector2 Left => _helped ? _to : Vector2.zero;
        Vector2 _to, _level; float _jolt, _ahead, _wait, _speed; bool _helped;

        public void Clear() { Now = _to = _level = Vector2.zero; _jolt = _ahead = _wait = 0f; _helped = false; }

        /// <summary>One shot, or on an automatic without help one round.</summary>
        public void Kick(Vector2 degrees, float recovery, float hold) { _to += degrees; _speed = recovery; _wait = hold; _helped = false; }

        /// <summary>One round of an automatic with help. round: counted from 0 in this burst. Returns the degrees up that belong to the aim, because the finger had pulled for them before they came.</summary>
        public float Kick(Vector2 degrees, float recovery, float interval, int round, in Help help)
        {
            if (round == 0) { _level = Vector2.zero; _ahead = 0f; }
            var kick = degrees * Mathf.Lerp(help.First, help.Rest, round * round / 9f); kick.x *= help.Side;
            var settle = Mathf.Min(1f, recovery * interval * help.Settle); var stays = new Vector2(kick.x - settle * _level.x, Mathf.Max(0f, kick.y - settle * _level.y)); _level += stays; _jolt += Mathf.Max(0f, kick.y - stays.y) * help.Jolt;
            var paid = Mathf.Min(_ahead, stays.y); _ahead -= paid; Kick(new Vector2(stays.x, stays.y - paid), recovery, interval * 1.5f); _helped = true; Now.y -= paid; return paid;
        }

        /// <summary>The finger, mouse or stick turns the view. What goes against the climb is taken from it; the rest is returned and moves the aim. With help it also remembers what was pulled too early, and following a target up keeps the climb that helped to get there.</summary>
        public Vector2 Pull(Vector2 degrees)
        {
            var spend = new Vector2(Against(degrees.x, _to.x), Against(degrees.y, _to.y)); _to += spend; Now += spend; degrees -= spend; if (!_helped || _wait <= 0f) return degrees;
            var up = Mathf.Max(0f, degrees.y); var back = Mathf.Min(_ahead, up); _ahead += Mathf.Max(0f, -degrees.y) - back;
            var kept = Mathf.Clamp(2f * (up - back), 0f, Mathf.Max(0f, _to.y)); _to.y -= kept; Now.y -= kept; degrees.y += kept; return degrees;
        }
        static float Against(float move, float climb) => move * climb < 0f ? Mathf.Sign(move) * Mathf.Min(Mathf.Abs(move), Mathf.Abs(climb)) : 0f;

        public void Tick(float dt)
        {
            _wait -= dt; if (_wait <= 0f) _to = Vector2.MoveTowards(_to, Vector2.zero, Mathf.Max(_speed, _to.magnitude * 6f) * dt);
            _jolt *= Mathf.Pow(2f, -dt / 0.02f); Now = Vector2.Lerp(_to + new Vector2(0f, _jolt), Now, Mathf.Pow(2f, -dt / 0.016f));
        }
    }
}
