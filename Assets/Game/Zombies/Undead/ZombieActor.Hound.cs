using UnityEngine;
using UnityEngine.AI;

namespace Hardscope
{
    /// <summary>
    /// How a hound fights. It is two metres long: one that walks up to the player like the others stands inside them and shows its back. So it leaps out of its run, or circles with its eyes on the player until its turn has come. Then it crouches,
    /// leaps at the height of the face, bites, flies past, lands beside the player and goes round to where they look. How often it bites is up to the same clock as before.
    /// </summary>
    public partial class ZombieActor
    {
        // Metres from the player's middle to its own. Its nose is 1.05 m ahead of that on the ground and 1.45 m in the leap.
        const float LeapFrom = 3.9f, LeapAfter = 4.85f, TakeOffFrom = 2.4f, BiteFrom = 1.85f, Circle = 2.2f, Jaws = 1.35f, Bite = 0.8f;      // its jaws are that far ahead of its middle, and get hold of somebody that near to them
        const float TakeOff = 0.19f, Landing = 0.23f;       // seconds from the crouch to the leap, and from the bite to the ground
        const float LeapSpeed = 8.5f, CircleSpeed = 3.4f;
        float _leapAt, _leapHeight, _height, _sink; int _side = 1; bool _led; Vector3 _flight, _aim;

        /// <summary>Near the player and in sight of them: leaps when it is its turn, circles until then. False: it has yet to get there.</summary>
        bool Prowl(float dt, float now)
        {
            var hero = _mode.Hero; var perch = _mode.HeroPerch; var to = hero.transform.position - transform.position; var dy = Mathf.Abs(to.y); to.y = 0f; var d = Mathf.Max(0.01f, to.magnitude); to /= d;
            // Where the player will be when the jaws close: it leaps early at one who runs into it, and has to come closer to one who runs away.
            var then = d + Vector3.Dot(hero.Velocity, to) * 0.41f;
            var near = _mode.HeroUp && !_agent.isOnOffMeshLink && Mathf.Min(d, then) < LeapFrom + perch && then < LeapAfter + perch && dy < 1.7f + perch && CanTouch(hero); if (near) Visual.Watch(hero.EyePosition);
            if (near && now >= _nextAttack)
            {
                if (_director.TakeLeap(now)) { StartAttack(now); _leapAt = now; _leapHeight = Mathf.Clamp(hero.EyePosition.y - transform.position.y - 1.42f, 0f, 1.3f); Leap(dt, now); return true; }
                _nextAttack = now + 0.86f + Random.Range(0.1f, 0.45f);      // another one bites in that very moment: once more round
            }
            if (!near || d > Circle + 0.3f + perch) { if (_led) { _led = false; _agent.velocity = _velocity; } return false; }

            // Its place in the circle lies before the player's eyes. There it paces up and down.
            var look = hero.AimDirection; look.y = 0f; var round = Vector3.SignedAngle(-to, Quaternion.AngleAxis(_fan, Vector3.up) * look, Vector3.up); if (Mathf.Abs(round) > 20f) _side = round > 0f ? 1 : -1;
            for (var i = 0; i < 2; i++, _side = -_side)
            {
                var goal = hero.transform.position + Quaternion.AngleAxis(_side * 35f, Vector3.up) * -to * Circle - transform.position; goal.y = 0f; goal = goal.normalized;
                if (NavMesh.Raycast(transform.position, transform.position + goal * 0.6f, out _, NavMesh.AllAreas)) continue;
                Step(goal * CircleSpeed, dt); Face(goal + to * 0.5f, dt); return true;
            }
            Step(Vector3.zero, dt); Face(to, dt); return true;
        }

        void Leap(float dt, float now)
        {
            var hero = _mode.Hero; var perch = _mode.HeroPerch; var to = hero.transform.position - transform.position; var dy = Mathf.Abs(to.y); to.y = 0f; var d = Mathf.Max(0.01f, to.magnitude); to /= d;
            if (!_struck && now >= _hitAt)
            {
                _struck = true; _flight = Past(hero, to); if (_mode.HeroUp && (to * d - transform.forward * Jaws).magnitude < Bite + perch && dy < 1.7f + perch && CanTouch(hero)) { _director.TakeStrike(now); Strike(hero); }
            }
            if (!_struck)
            {
                // Out of the run it does not slow down, out of the circle it crouches where it is. In the air it keeps its line: stepping straight back is no escape, stepping aside is.
                var crouched = now < _leapAt + TakeOff; if (crouched) _aim = to; var left = Mathf.Max(dt, (crouched ? _leapAt + TakeOff : _hitAt) - now); var way = crouched ? d - Mathf.Clamp(d, Circle - 0.1f, TakeOffFrom) : Vector3.Dot(to * d, _aim) - BiteFrom;
                Step(_aim * Mathf.Clamp(way / left + Vector3.Dot(hero.Velocity, _aim), -4f, LeapSpeed), dt, 45f); Face(_aim, dt); Visual.Watch(hero.EyePosition);
            }
            else { Step(_flight * (1f - Mathf.InverseLerp(_hitAt + Landing, _until, now)), dt, 30f); Face(_flight, dt); }
            var u = Mathf.InverseLerp(_leapAt + TakeOff, _hitAt + Landing, now); var up = _height > 0f; Lift(_leapHeight * 4f * u * (1f - u)); if (up && _height <= 0f) Services.Audio.PlayAt(Cues.Land, transform.position, 0.6f, _pitch * 1.2f);
            if (now < _until) return;
            _nextAttack = now + Random.Range(0.1f, 0.45f); _nextPath = 0f; State = Mind.Hunting;
        }

        /// <summary>Its flight after the bite: past the player on the side they look to, so that it lands beside them. Where there is no room it drops back.</summary>
        Vector3 Past(Actor hero, Vector3 to)
        {
            var right = Vector3.Cross(Vector3.up, to); var look = Vector3.Dot(hero.AimDirection, right); _side = look > 0.3f ? 1 : look < -0.3f ? -1 : -_side;
            for (var i = 0; i < 2; i++, _side = -_side)
            {
                var land = hero.transform.position + right * (_side * 1.3f) - to * 0.4f; if (NavMesh.Raycast(transform.position, land, out _, NavMesh.AllAreas)) continue;
                land -= transform.position; land.y = 0f; return land / Landing;
            }
            return to * -1.5f;
        }

        /// <summary>Moves it by hand, without the agent's own will but still only where there is floor.</summary>
        void Step(Vector3 velocity, float dt, float grip = 10f)
        {
            _led = true; _agent.speed = 0f; _agent.velocity = Vector3.zero; _velocity = Vector3.Lerp(velocity, _velocity, Mathf.Exp(-grip * dt)); _agent.Move(_velocity * dt); Show(_velocity.magnitude, dt);
        }

        void Lift(float height) { _height = height; Visual.transform.localPosition = new Vector3(0f, height, 0f); }
        /// <summary>Whatever ended the leap in the middle: down it comes.</summary>
        void Sink(float dt) { _sink += 18f * dt; Lift(Mathf.Max(0f, _height - _sink * dt)); if (_height <= 0f) _sink = 0f; }
    }
}
