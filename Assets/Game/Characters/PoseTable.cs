using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// A movement of the whole body written down as a table: one line per moment for hips, trunk, head, hands and feet. In between everything swings smoothly, and what has the same place in two lines stays exactly there: a hand on the ground does not slide.
    /// Metres of a body of normal size from its root (right, up, forward). Degrees: forward, to the right, tipped to the left. A line that is read has two numbers more: how much each hand lies on the ground.
    /// </summary>
    public sealed class PoseTable
    {
        /// <summary>Where the columns begin; column 0 is the time. A foot has a fourth number, how far its toes point down.</summary>
        public const int Hips = 1, Turn = 4, Bend = 7, Look = 10, HandL = 12, HandR = 15, FootL = 18, FootR = 22, Columns = 26, GripL = 26, GripR = 27, Size = 28;
        /// <summary>A hand at exactly this height lies on the ground.</summary>
        public const float Lies = 0.05f;
        readonly float[][] _line, _slope;
        public float Length => _line[^1][0];

        public PoseTable(params float[][] lines)
        {
            _line = lines; _slope = new float[lines.Length][];
            for (var i = 0; i < lines.Length; i++)
            {
                _slope[i] = new float[Columns]; if (i == 0 || i == lines.Length - 1) continue; var h0 = lines[i][0] - lines[i - 1][0]; var h1 = lines[i + 1][0] - lines[i][0];
                for (var c = 1; c < Columns; c++) { var a = (lines[i][c] - lines[i - 1][c]) / h0; var b = (lines[i + 1][c] - lines[i][c]) / h1; if (a * b > 0f) _slope[i][c] = 3f * (h0 + h1) / ((2f * h1 + h0) / a + (h1 + 2f * h0) / b); }
            }
        }

        /// <summary>The line at this moment. mirror: left is right.</summary>
        public void Read(float time, float[] into, bool mirror = false)
        {
            var i = 0; while (i < _line.Length - 2 && time > _line[i + 1][0]) i++; var a = _line[i]; var b = _line[i + 1]; var h = b[0] - a[0]; var u = Mathf.Clamp01((time - a[0]) / h); var u2 = u * u; var u3 = u2 * u; into[0] = time;
            for (var c = 1; c < Columns; c++) into[c] = (2f * u3 - 3f * u2 + 1f) * a[c] + (3f * u2 - 2f * u3) * b[c] + h * ((u3 - 2f * u2 + u) * _slope[i][c] + (u3 - u2) * _slope[i + 1][c]);
            var ease = 3f * u2 - 2f * u3; for (var k = 0; k < 2; k++) into[GripL + k] = Mathf.Lerp(Flat(a[HandL + k * 3 + 1]), Flat(b[HandL + k * 3 + 1]), ease); if (!mirror) return; (into[GripL], into[GripR]) = (into[GripR], into[GripL]);
            for (var c = 0; c < 3; c++) (into[HandL + c], into[HandR + c]) = (into[HandR + c], into[HandL + c]); for (var c = 0; c < 4; c++) (into[FootL + c], into[FootR + c]) = (into[FootR + c], into[FootL + c]);
            foreach (var c in Sideways) into[c] = -into[c];
        }
        static float Flat(float height) => Mathf.Abs(height - Lies) < 0.001f ? 1f : 0f;
        static readonly int[] Sideways = { Hips, Turn + 1, Turn + 2, Bend + 1, Bend + 2, Look + 1, HandL, HandR, FootL, FootR };
        public static Vector3 At(float[] line, int column) => new(line[column], line[column + 1], line[column + 2]);
    }

    /// <summary>Puts a line of a PoseTable on a skeleton, over what the animation has written.</summary>
    public sealed class Poser
    {
        const int Main = (int)Bone.L_Thumb1; static readonly Vector3 KneeL = new(0.961f, -0.04f, 0.275f), KneeR = new(0.961f, 0.04f, -0.275f), ElbowL = new(-0.684f, 0.715f, 0.144f), ElbowR = new(-0.684f, -0.715f, -0.144f);
        readonly Quaternion[] _was = new Quaternion[Main];

        /// <summary>paw: how much higher than a man's its wrist stays when the hand is on the ground (long claws).</summary>
        public void Apply(BodyRig rig, float[] line, float weight = 1f, float paw = 0f, float jaw = 12f)
        {
            if (weight <= 0f) return; var hips = rig.bones[0]; var from = hips.localPosition; if (weight < 1f) for (var i = 0; i < Main; i++) _was[i] = rig.bones[i].localRotation;
            hips.localPosition = PoseTable.At(line, PoseTable.Hips); hips.localRotation = Quaternion.Euler(PoseTable.At(line, PoseTable.Turn)); var bend = PoseTable.At(line, PoseTable.Bend);
            rig[Bone.Spine].localRotation = Quaternion.Euler(bend * 0.3f); rig[Bone.Spine1].localRotation = rig[Bone.Spine2].localRotation = Quaternion.Euler(bend * 0.35f);
            var chest = rig[Bone.Spine2].rotation; var look = rig.Root.rotation * Quaternion.Euler(line[PoseTable.Look], line[PoseTable.Look + 1], 0f); look = Quaternion.RotateTowards(chest, look, 75f); rig[Bone.Neck].rotation = Quaternion.Slerp(chest, look, 0.45f); rig[Bone.Head].rotation = look; rig[Bone.Jaw].localRotation = Quaternion.Euler(jaw, 0f, 0f);
            Arm(rig, PoseTable.At(line, PoseTable.HandL), Bone.L_Clavicle, -1f, ElbowL, paw, line[PoseTable.GripL]); Arm(rig, PoseTable.At(line, PoseTable.HandR), Bone.R_Clavicle, 1f, ElbowR, paw, line[PoseTable.GripR]);
            Leg(rig, PoseTable.At(line, PoseTable.FootL), line[PoseTable.FootL + 3], Bone.L_Thigh, -1f, KneeL); Leg(rig, PoseTable.At(line, PoseTable.FootR), line[PoseTable.FootR + 3], Bone.R_Thigh, 1f, KneeR);
            if (weight >= 1f) return; for (var i = 0; i < Main; i++) rig.bones[i].localRotation = Quaternion.Slerp(_was[i], rig.bones[i].localRotation, weight); hips.localPosition = Vector3.Lerp(from, hips.localPosition, weight);
        }

        static void Arm(BodyRig rig, Vector3 at, Bone clavicle, float side, Vector3 hinge, float paw, float ground)
        {
            var c = rig[clavicle]; var a = rig[clavicle + 1]; var b = rig[clavicle + 2]; var h = rig[clavicle + 3]; var root = rig.Root; var size = root.localScale.y; var target = root.TransformPoint(at + Vector3.up * (paw * ground));
            // The shoulder comes along with the reach.
            c.localRotation = a.localRotation = b.localRotation = h.localRotation = Quaternion.identity; var to = target - c.position; c.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a.position - c.position, to), 0.24f * Mathf.Clamp01(to.magnitude / (0.6f * size))) * c.rotation;
            var pole = a.position + (root.right * (side * Mathf.Lerp(0.35f, 0.6f, ground)) + Vector3.up * Mathf.Lerp(-0.35f, 0.1f, ground) - root.forward * Mathf.Lerp(0.25f, 0.4f, ground)) * size; Limb.Reach(a, b, h, target, pole, hinge); h.localRotation = Quaternion.identity; if (ground <= 0f) return;
            // On the ground: palm down, fingers ahead and a little out.
            var j = rig.Body.joints; var finger = (j[side < 0f ? (int)Bone.L_Middle1 : (int)Bone.R_Middle1] - j[(int)clavicle + 3]).normalized; var back = Vector3.Cross(finger, new Vector3(side * 0.0014f, -0.0085f, -0.0647f)); if (back.y < 0f) back = -back; var down = 0.12f + paw * 2.4f;
            h.rotation = Quaternion.Slerp(h.rotation, Quaternion.LookRotation(root.forward + root.right * (side * 0.35f) - Vector3.up * down, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(finger, back)), ground); ShareTwist(b, h, 0.5f);
        }

        /// <summary>One wrist to a point in the world, with the shoulder's help. The elbow stays low and outside.</summary>
        public static void Hand(BodyRig rig, bool left, Vector3 target, Vector3 fingers, Vector3 back, float weight)
        {
            var clavicle = left ? Bone.L_Clavicle : Bone.R_Clavicle; var side = left ? -1f : 1f; var c = rig[clavicle]; var a = rig[clavicle + 1]; var b = rig[clavicle + 2]; var h = rig[clavicle + 3]; var root = rig.Root; var size = root.localScale.y; var turn = h.rotation;
            c.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(a.position - c.position, target - c.position), 0.26f * weight) * c.rotation; Limb.Reach(a, b, h, target, a.position + (root.right * (side * 0.5f) - Vector3.up * 0.45f - root.forward * 0.15f) * size, left ? ElbowL : ElbowR, weight);
            var j = rig.Body.joints; var finger = (j[left ? (int)Bone.L_Middle1 : (int)Bone.R_Middle1] - j[(int)clavicle + 3]).normalized; var up = Vector3.Cross(finger, new Vector3(side * 0.0014f, -0.0085f, -0.0647f)); if (up.y < 0f) up = -up; h.rotation = Quaternion.Slerp(turn, Quaternion.LookRotation(fingers, back) * Quaternion.Inverse(Quaternion.LookRotation(finger, up)), weight); ShareTwist(b, h, 0.4f);
        }
        /// <summary>One ankle to a point in the world; the foot keeps its turn.</summary>
        public static void Foot(BodyRig rig, bool left, Vector3 target, float weight = 1f) { var t = left ? Bone.L_Thigh : Bone.R_Thigh; Limb.Reach(rig[t], rig[t + 1], rig[t + 2], target, rig[t].position + rig.Root.forward + rig.Root.right * (left ? -0.2f : 0.2f), left ? KneeL : KneeR, weight); }

        /// <summary>The forearm takes part of the wrist's roll, as a real one does.</summary>
        static void ShareTwist(Transform forearm, Transform hand, float share)
        {
            var axis = (hand.position - forearm.position).normalized; var rel = hand.rotation * Quaternion.Inverse(forearm.rotation); var twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(rel.x * axis.x + rel.y * axis.y + rel.z * axis.z, rel.w) * Mathf.Rad2Deg); var keep = hand.rotation; forearm.rotation = Quaternion.AngleAxis(twist * share, axis) * forearm.rotation; hand.rotation = keep;
        }

        static void Leg(BodyRig rig, Vector3 at, float toes, Bone thigh, float side, Vector3 hinge)
        {
            var a = rig[thigh]; var b = rig[thigh + 1]; var c = rig[thigh + 2]; var root = rig.Root; var size = root.localScale.y; a.localRotation = b.localRotation = c.localRotation = Quaternion.identity;
            Limb.Reach(a, b, c, root.TransformPoint(at), a.position + (root.forward + root.right * (side * 0.22f) + Vector3.up * 0.1f) * size, hinge); c.rotation = root.rotation * Quaternion.Euler(toes, side * 10f, 0f); rig[thigh + 3].localRotation = Quaternion.identity;
        }
    }
}
