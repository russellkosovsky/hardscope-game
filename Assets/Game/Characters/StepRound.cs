using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Feet of somebody who turns on the spot: each stands where it stood in the world until the body has turned too far away from it, then it is lifted and set down where it belongs, one after the other. Without this both feet would grind over the floor with every turn.
    /// </summary>
    public sealed class StepRound
    {
        const float Turn = 20f, Away = 0.13f, Time = 0.36f, Lift = 0.075f;
        readonly Vector3[] _at = new Vector3[2], _from = new Vector3[2]; readonly float[] _yaw = new float[2], _fromYaw = new float[2], _step = { 1f, 1f }; float _weight, _lastYaw; int _last; bool _known;

        public void Reset() { _known = false; _weight = 0f; }

        /// <summary>After the clip has posed the legs. still: he stands and does nothing with his legs. Returns the foot that has just come down (0 left, 1 right), or -1.</summary>
        public int Apply(BodyRig rig, Transform body, bool still, float dt)
        {
            var yaw = body.eulerAngles.y; var size = rig.Root.lossyScale.y; var rate = _known ? Mathf.DeltaAngle(_lastYaw, yaw) / Mathf.Max(dt, 1e-4f) : 0f; _lastYaw = yaw; var down = -1;
            if (still && (!_known || _weight <= 0f)) { for (var i = 0; i < 2; i++) { _at[i] = Ankle(rig, i).position; _yaw[i] = yaw; _step[i] = 1f; } _known = true; }
            _weight = Mathf.MoveTowards(_weight, still ? 1f : 0f, dt / (still ? 0.12f : 0.18f)); if (_weight <= 0f) return -1; var hips = rig.bones[0]; var sink = 0f;
            for (var i = 0; i < 2; i++)
            {
                var foot = Ankle(rig, i); var home = foot.position; var other = 1 - i;
                if (_step[i] >= 1f && _step[other] >= 1f && still)
                {
                    var off = Mathf.Abs(Mathf.DeltaAngle(_yaw[i], yaw)); var away = Flat(home - _at[i]).magnitude; var due = off / Turn + away / (Away * size); var others = Mathf.Abs(Mathf.DeltaAngle(_yaw[other], yaw)) / Turn + Flat(Ankle(rig, other).position - _at[other]).magnitude / (Away * size);
                    if (due > 1f && (due > others || _last != i)) { _step[i] = 0f; _from[i] = _at[i]; _fromYaw[i] = _yaw[i]; _last = i; }
                }
                if (_step[i] >= 1f) continue; _step[i] = Mathf.Min(1f, _step[i] + dt / (Time * Mathf.Lerp(1f, 0.7f, Mathf.InverseLerp(60f, 200f, Mathf.Abs(rate))))); var k = Mathf.SmoothStep(0f, 1f, _step[i]);
                // It comes down where the body will be when the next step begins, not where it is now.
                var lead = Mathf.Clamp(rate * 0.16f, -Turn, Turn); var goal = body.position + Quaternion.AngleAxis(lead, Vector3.up) * (home - body.position); _at[i] = Vector3.Lerp(_from[i], goal, k) + Vector3.up * (Mathf.Sin(_step[i] * Mathf.PI) * Lift * size); _yaw[i] = _fromYaw[i] + Mathf.DeltaAngle(_fromYaw[i], yaw + lead) * k; if (_step[i] >= 1f) { _at[i] = goal; down = i; }
                sink = Mathf.Max(sink, Mathf.Sin(_step[i] * Mathf.PI));
            }
            for (var i = 0; i < 2; i++) if (_step[i] >= 1f) _at[i].y = Mathf.Lerp(_at[i].y, Ankle(rig, i).position.y, 1f - Mathf.Exp(-dt * 12f));
            var l = Ankle(rig, 0); var r = Ankle(rig, 1); var pl = l.position; var pr = r.position; var ql = l.rotation; var qr = r.rotation; hips.position += Vector3.down * (0.018f * size * sink * _weight);
            Poser.Foot(rig, true, Vector3.Lerp(pl, _at[0], _weight)); Poser.Foot(rig, false, Vector3.Lerp(pr, _at[1], _weight)); l.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(yaw, _yaw[0]) * _weight, Vector3.up) * ql; r.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(yaw, _yaw[1]) * _weight, Vector3.up) * qr; return down;
        }
        static Transform Ankle(BodyRig rig, int i) => rig[i == 0 ? Bone.L_Foot : Bone.R_Foot];
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
