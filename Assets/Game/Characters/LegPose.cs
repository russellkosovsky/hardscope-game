using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Hips and legs of one body as plain numbers: read once a frame after the clip, moved by everything that has to do with walking, written back once.
    /// To ask the engine where a single bone is costs about as much as to work out a whole leg here.
    /// </summary>
    public sealed class LegPose
    {
        static readonly Vector3 HingeL = new(0.961f, -0.04f, 0.275f), HingeR = new(0.961f, 0.04f, -0.275f);

        /// <summary>One leg in the world. The toes hang on the foot, Curl is their own turn.</summary>
        public struct Leg
        {
            public Vector3 Thigh, Knee, Foot; public Quaternion ThighTurn, ShinTurn, FootTurn, Curl; public Bones Is;
            public readonly Vector3 Toe => Foot + FootTurn * Is.Toe;
            public readonly Quaternion ToeTurn { get => FootTurn * Curl; }
            /// <summary>The sole under the ball of the foot, and under the heel.</summary>
            public readonly Vector3 Ball { get { var t = Toe; t.y -= Is.ToeHigh; return t; } }
            /// <summary>From the ankle to the sole under the ball, with the foot flat on the ground and pointing ahead.</summary>
            public readonly Vector3 Reach => Is.Reach;
            public readonly float Long => Is.Upper + Is.Lower;
        }

        /// <summary>What does not change while a man wears one body: where the joints sit, in metres, and how a bone lies in the frame of its own direction and hinge.</summary>
        public sealed class Bones { public Vector3 Thigh, Knee, Foot, Toe, Reach; public float Upper, Lower, High, ToeHigh; public Quaternion UpperFrame, LowerFrame; public Vector3 Hinge; }

        public Vector3 Root, Hips; public Quaternion Facing, HipsTurn; public float Size; public Leg L, R; bool _hipsMoved, _legsMoved;
        readonly Transform[] _t = new Transform[9]; Transform _root; BodyAsset _body; readonly Bones _l = new(), _r = new();

        /// <summary>False until it has been read once.</summary>
        public bool Known => _body != null;

        void Learn(BodyRig rig, float size)
        {
            _body = rig.Body; Size = size; _root = rig.Root; _t[0] = rig[Bone.Hips]; for (var i = 0; i < 4; i++) { _t[1 + i] = rig[Bone.L_Thigh + i]; _t[5 + i] = rig[Bone.R_Thigh + i]; }
            One(_l, (int)Bone.L_Thigh, HingeL); One(_r, (int)Bone.R_Thigh, HingeR); L.Is = _l; R.Is = _r;
            void One(Bones b, int at, Vector3 hinge)
            {
                var j = _body.joints; b.Thigh = (j[at] - j[0]) * size; b.Knee = (j[at + 1] - j[at]) * size; b.Foot = (j[at + 2] - j[at + 1]) * size; b.Toe = (j[at + 3] - j[at + 2]) * size; b.Upper = b.Knee.magnitude; b.Lower = b.Foot.magnitude; b.High = j[at + 2].y * size; b.ToeHigh = j[at + 3].y * size;
                b.Reach = (new Vector3(j[at + 3].x, 0f, j[at + 3].z) - j[at + 2]) * size; b.UpperFrame = Quaternion.Inverse(Frame(b.Knee, hinge)); b.LowerFrame = Quaternion.Inverse(Frame(b.Foot, hinge)); b.Hinge = hinge;
            }
        }

        public void Read(BodyRig rig)
        {
            var size = rig.Root.localScale.x; if (rig.Body != _body || size != Size || rig.Root != _root) Learn(rig, size); _hipsMoved = _legsMoved = false;
            _root.GetPositionAndRotation(out Root, out Facing); _t[0].GetLocalPositionAndRotation(out var p, out var q); Hips = Root + Facing * (p * size); HipsTurn = Facing * q; One(ref L, 1); One(ref R, 5);
        }
        void One(ref Leg l, int at)
        {
            l.Thigh = Hips + HipsTurn * l.Is.Thigh; l.ThighTurn = HipsTurn * _t[at].localRotation; l.Knee = l.Thigh + l.ThighTurn * l.Is.Knee; l.ShinTurn = l.ThighTurn * _t[at + 1].localRotation; l.Foot = l.Knee + l.ShinTurn * l.Is.Foot; l.FootTurn = l.ShinTurn * _t[at + 2].localRotation; l.Curl = _t[at + 3].localRotation;
        }

        /// <summary>Gives the bones what has been changed.</summary>
        public void Write()
        {
            if (_hipsMoved) { var back = Inverse(Facing); _t[0].SetLocalPositionAndRotation(back * (Hips - Root) / Size, back * HipsTurn); }
            if (_hipsMoved || _legsMoved) { One(L, 1); One(R, 5); } _hipsMoved = _legsMoved = false;
            void One(in Leg l, int at) { _t[at].localRotation = Inverse(HipsTurn) * l.ThighTurn; _t[at + 1].localRotation = Inverse(l.ThighTurn) * l.ShinTurn; _t[at + 2].localRotation = Inverse(l.ShinTurn) * l.FootTurn; _t[at + 3].localRotation = l.Curl; }
        }

        /// <summary>The hips go, and the legs with them, as one piece.</summary>
        public void Move(Vector3 by)
        {
            if (by.x == 0f && by.y == 0f && by.z == 0f) return; Hips += by; One(ref L); One(ref R); _hipsMoved = true; void One(ref Leg l) { l.Thigh += by; l.Knee += by; l.Foot += by; }
        }
        /// <summary>The hips turn on the spot, and the legs with them.</summary>
        public void Turn(Quaternion q)
        {
            HipsTurn = q * HipsTurn; One(ref L); One(ref R); _hipsMoved = true;
            void One(ref Leg l) { l.Thigh = Hips + q * (l.Thigh - Hips); l.Knee = Hips + q * (l.Knee - Hips); l.Foot = Hips + q * (l.Foot - Hips); l.ThighTurn = q * l.ThighTurn; l.ShinTurn = q * l.ShinTurn; l.FootTurn = q * l.FootTurn; }
        }

        /// <summary>Puts an ankle at target with this turn of the foot, the knee bending toward pole. Same rule as Limb.Reach.</summary>
        public void Reach(ref Leg l, Vector3 target, Vector3 pole, Quaternion turn)
        {
            var b = l.Is; var l1 = b.Upper; var l2 = b.Lower; var v = target - l.Thigh; var m = v.magnitude; var u = m > 1e-5f ? v / m : Vector3.down; var d = Mathf.Clamp(m, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f);
            var bend = pole - l.Thigh; bend -= u * Vector3.Dot(bend, u); if (bend.sqrMagnitude < 1e-6f) { bend = l.Knee - l.Thigh; bend -= u * Vector3.Dot(bend, u); } bend /= Mathf.Max(1e-6f, bend.magnitude);
            var cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d); var sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos)); var upper = u * (cos * l1) + bend * (sin * l1); var lower = u * d - upper; var axis = Vector3.Cross(upper, lower); if (axis.sqrMagnitude < 1e-8f) axis = l.ThighTurn * b.Hinge;
            l.ThighTurn = Frame(upper, axis) * b.UpperFrame; l.ShinTurn = Frame(lower, axis) * b.LowerFrame; l.Knee = l.Thigh + upper; l.Foot = l.Thigh + u * d; l.FootTurn = turn; _legsMoved = true;
        }
        public void Curl(ref Leg l, Quaternion toes) { l.Curl = Inverse(l.FootTurn) * toes; _legsMoved = true; }

        /// <summary>The frame of a bone: z along it, y at right angles to it and its hinge.</summary>
        static Quaternion Frame(Vector3 dir, Vector3 hinge)
        {
            // LookRotation(dir, dir x hinge), written out.
            var z = dir / dir.magnitude; var up = Vector3.Cross(z, hinge); var x = Vector3.Cross(up, z); x /= x.magnitude; var y = Vector3.Cross(z, x); var t = x.x + y.y + z.z;
            if (t > 0f) { var s = Mathf.Sqrt(t + 1f) * 2f; return new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, s * 0.25f); }
            if (x.x > y.y && x.x > z.z) { var s = Mathf.Sqrt(1f + x.x - y.y - z.z) * 2f; return new Quaternion(s * 0.25f, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s); }
            if (y.y > z.z) { var s = Mathf.Sqrt(1f + y.y - x.x - z.z) * 2f; return new Quaternion((y.x + x.y) / s, s * 0.25f, (z.y + y.z) / s, (z.x - x.z) / s); }
            { var s = Mathf.Sqrt(1f + z.z - x.x - y.y) * 2f; return new Quaternion((z.x + x.z) / s, (z.y + y.z) / s, s * 0.25f, (x.y - y.x) / s); }
        }
        static Quaternion Inverse(Quaternion q) => new(-q.x, -q.y, -q.z, q.w);
    }
}
