using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A blow at arm's length, with the knife or with the rifle in his hands: a short wind-up, one long step at the man, and hips, back and shoulder go through with the arm. It lands 0.14 s after the order, as it does in play;
    /// then he presses on for a moment, pulls back and steps home. While he runs his legs run on and only the rest of him goes at the man.
    /// </summary>
    sealed class Blow
    {
        public const float Seconds = 0.8f, Lands = 0.14f; const float Near = 0.90f, Longest = 1.12f;
        float _at = -99f; Actor _on; Vector3 _goal, _way; bool _had;

        /// <summary>0 to 1: shoulder drawn back; everything thrown forward; the step; the hand low at his ribs, where a stab comes from; the hand at the man; pushing on after the hit.</summary>
        public float Wind, Drive, Step, Low, Reach, Press; public float Time { get; private set; } = -1f;
        public bool Busy => Time >= 0f;
        /// <summary>Flat, at the man.</summary>
        public Vector3 Way => _way;
        public Quaternion Front => Quaternion.LookRotation(_way);
        /// <summary>The middle of his body when it lands, and what he is hit at: the front of his vest.</summary>
        public Vector3 Goal => _goal; public Vector3 Skin(float size) => _goal + new Vector3(0f, 0.16f, 0f) * size - _way * (0.15f * size);
        /// <summary>How far the hips go, metres.</summary>
        public float Gap { get; private set; }

        public void Begin(Actor on, float since = 0f) { _at = UnityEngine.Time.time - since; _way = default; _on = on; _had = on; Gap = 0f; }
        public void Clear() { _at = -99f; Time = -1f; _on = null; }

        /// <summary>Once each frame. root: where he stands. ahead: where he aims, flat.</summary>
        public void Update(Vector3 root, Vector3 ahead, float size)
        {
            var t = UnityEngine.Time.time - _at; if (t is < 0f or >= Seconds) { Time = -1f; _on = null; return; } Time = t;
            // The man he goes for is followed until it lands; from then on the place stays.
            if (t <= Lands + 0.02f || _way == default) { if (_on) _goal = _on.BodyCenter; else if (!_had) _goal = root + ahead * (1.45f * size) + Vector3.up * size; _way = _goal - root; _way.y = 0f; _way = _way.sqrMagnitude > 0.04f ? _way.normalized : ahead; }
            Gap = Mathf.Clamp(Vector3.Dot(_goal - root, _way) - Near * size, -0.15f, Longest * size);
            Wind = S(t, 0f, 0.045f) * (1f - S(t, 0.05f, 0.11f)); var u = Mathf.Clamp01((t - 0.025f) / (Lands - 0.025f)); Drive = u * u * (2f - u) * (1f - S(t, 0.32f, 0.70f)); Step = Mathf.Clamp01((t - 0.02f) / (Lands - 0.02f)) * (1f - S(t, 0.36f, 0.66f)); Low = S(t, 0f, 0.045f) * (1f - S(t, 0.34f, 0.6f)); Reach = u * u * (1f - S(t, 0.27f, 0.44f)); Press = S(t, Lands, 0.22f) * (1f - S(t, 0.27f, 0.36f));
        }
        /// <summary>How high the foot is lifted on its way there and back, 0 to 1.</summary>
        public float Lift => Time < Lands ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time - 0.01f) / (Lands - 0.01f))) : Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time - 0.36f) / 0.30f));
        static float S(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
    }

    /// <summary>The long step of a lunge: the right foot goes past the left and lands as the blow does; the left one goes up on its toes and is dragged along where the leg is too short.</summary>
    readonly struct Stride
    {
        readonly Vector3 _left, _right; readonly Quaternion _leftTurn, _rightTurn;
        Stride(BodyRig r) { _left = r[Bone.L_Foot].position; _right = r[Bone.R_Foot].position; _leftTurn = r[Bone.L_Foot].rotation; _rightTurn = r[Bone.R_Foot].rotation; }
        /// <summary>Remembers where the feet are before the hips move.</summary>
        public static Stride Of(BodyRig rig) => new(rig);

        /// <summary>much: 0 while he runs or is in the air, then his feet stay where his stride has them.</summary>
        public void Take(BodyRig rig, Blow blow, Vector3 root, float much)
        {
            var size = rig.Root.localScale.x; var side = Vector3.Cross(Vector3.up, blow.Way); var step = blow.Step * much; var far = Mathf.Clamp01(blow.Gap / size); var toes = far * blow.Drive * much;
            var to = root + blow.Way * (blow.Gap + 0.27f * size) + side * (0.09f * size); to.y = _right.y; Bend(rig, Bone.R_Thigh, Vector3.Lerp(_right, to, step) + Vector3.up * (blow.Lift * far * much * 0.11f * size), Quaternion.Slerp(_rightTurn, Quaternion.LookRotation(blow.Way) * Quaternion.Inverse(Quaternion.Euler(0f, rig.Root.eulerAngles.y, 0f)) * _rightTurn, step * 0.7f), new Vector3(0.961f, 0.04f, -0.275f));
            Bend(rig, Bone.L_Thigh, _left + Vector3.up * (0.08f * size * toes), Quaternion.AngleAxis(38f * toes, side) * _leftTurn, new Vector3(0.961f, -0.04f, 0.275f));
        }
        /// <summary>A foot goes no further from the hip than the leg is long.</summary>
        static void Bend(BodyRig rig, Bone thigh, Vector3 to, Quaternion turn, Vector3 hinge)
        {
            var foot = rig[thigh + 2]; var hip = rig[thigh].position; var leg = 0.985f * rig.Root.localScale.x * (rig[thigh + 1].localPosition.magnitude + foot.localPosition.magnitude); var down = hip.y - to.y; var most = Mathf.Sqrt(Mathf.Max(0.01f, leg * leg - down * down)); var off = new Vector3(to.x - hip.x, 0f, to.z - hip.z); if (off.magnitude > most) { off *= most / off.magnitude; to = new Vector3(hip.x + off.x, to.y, hip.z + off.z); }
            Limb.Reach(rig[thigh], rig[thigh + 1], foot, to, rig[thigh + 1].position + rig[thigh].forward, hinge); foot.rotation = turn;
        }
    }
}
