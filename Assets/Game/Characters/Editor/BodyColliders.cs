using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Fits hitboxes and ragdoll shapes to the meshes themselves, averaged over the bodies a prefab can wear.</summary>
    public static class BodyColliders
    {
        /// <summary>One collider: where it hangs, which vertices it wraps (by strongest bone) and which way it runs. to = next joint; default means straight up.</summary>
        readonly struct Part
        {
            public readonly int Bone, To; public readonly HitZone Zone; public readonly bool Box; public readonly int[] Skin;
            public Part(Bone bone, HitZone zone, bool box, Bone to, params Bone[] skin) : this((int)bone, zone, box, to == Hardscope.Bone.Count ? -1 : (int)to, skin.Select(b => (int)b).ToArray()) { }
            public Part(int bone, HitZone zone, bool box, int to, int[] skin) { Bone = bone; Zone = zone; Box = box; To = to; Skin = skin; }
        }
        static IEnumerable<Part> Parts()
        {
            yield return new(Bone.Head, HitZone.Head, false, Bone.Count, Bone.Head, Bone.Jaw); yield return new(Bone.Neck, HitZone.Neck, false, Bone.Head, Bone.Neck);
            yield return new(Bone.Spine2, HitZone.Chest, true, Bone.Count, Bone.Spine2, Bone.L_Clavicle, Bone.R_Clavicle); yield return new(Bone.Spine1, HitZone.Chest, true, Bone.Count, Bone.Spine1);
            yield return new(Bone.Spine, HitZone.Stomach, true, Bone.Count, Bone.Spine); yield return new(Bone.Hips, HitZone.Stomach, true, Bone.Count, Bone.Hips);
            foreach (var o in new[] { 0, 1 })
            {
                Bone S(Bone left) => (Bone)Enum.Parse(typeof(Bone), (o == 0 ? "L_" : "R_") + left.ToString()[2..]); var fingers = Enumerable.Range((int)S(Bone.L_Thumb1), 15).Select(i => (Bone)i).Append(S(Bone.L_Hand)).ToArray();
                yield return new(S(Bone.L_UpperArm), HitZone.Arm, false, S(Bone.L_Forearm), S(Bone.L_UpperArm)); yield return new(S(Bone.L_Forearm), HitZone.Arm, false, S(Bone.L_Hand), S(Bone.L_Forearm)); yield return new(S(Bone.L_Hand), HitZone.Arm, false, S(Bone.L_Middle2), fingers);
                yield return new(S(Bone.L_Thigh), HitZone.Leg, false, S(Bone.L_Calf), S(Bone.L_Thigh)); yield return new(S(Bone.L_Calf), HitZone.Leg, false, S(Bone.L_Foot), S(Bone.L_Calf)); yield return new(S(Bone.L_Foot), HitZone.Leg, false, S(Bone.L_Toe), S(Bone.L_Foot), S(Bone.L_Toe));
            }
        }

        struct Fit { public Vector3 Centre, Size; public Quaternion Turn; public float Radius, Height; }
        /// <summary>
        /// The same for the doll, but of the man and not of his coat: tails hang on the hips down to the knees, a gown hangs on the calves. With shapes as wide as that his own legs begin inside his hips and in each other, physics pushes them out through the floor, and he hops (both bosses did, half a metre; the Wailer a little).
        /// Where the first fit is that wide only the skin near the bone is measured. Only for the bodies of the White House (dressed): those of Blackridge keep their shapes.
        /// </summary>
        static Fit Flesh(Part p, BodyAsset[] bodies)
        {
            var f = Measure(p, bodies); var bone = (Bone)p.Bone; if (bone == Bone.Hips) return f.Height > 0.30f ? Measure(p, bodies, float.MaxValue, 0.14f) : f; var most = bone is Bone.L_Thigh or Bone.R_Thigh ? 0.113f : bone is Bone.L_Calf or Bone.R_Calf ? 0.092f : float.MaxValue; if (f.Radius <= most) return f;
            f = Measure(p, bodies, most); if (f.Height > 0.32f && new Vector2(f.Centre.x, f.Centre.z).magnitude < 0.05f) return f; var j = bodies[0].joints; var long_ = (j[p.To] - j[p.Bone]).magnitude; return new Fit { Turn = f.Turn, Centre = Vector3.up * (long_ * 0.5f), Radius = most * 0.8f, Height = long_ };      // hardly anything but cloth there
        }
        static Fit Measure(Part p, BodyAsset[] bodies, float wide = float.MaxValue, float below = float.MaxValue)
        {
            var sum = new Fit(); var n = 0; var turn = Quaternion.identity; var j0 = bodies[0].joints; if (p.To >= 0) turn = Quaternion.FromToRotation(Vector3.up, j0[p.To] - j0[p.Bone]);
            foreach (var b in bodies)
            {
                var m = b.lods[0]; var v = m.vertices; var w = m.boneWeights; var c = m.colors32; var at = b.joints[p.Bone]; var inv = Quaternion.Inverse(turn); var pts = new List<Vector3>();
                for (var i = 0; i < v.Length; i++) if (c[i].r < 56 && Array.IndexOf(p.Skin, w[i].boneIndex0) >= 0) pts.Add(inv * (v[i] - at));
                if (wide < float.MaxValue || below < float.MaxValue) pts.RemoveAll(x => new Vector2(x.x, x.z).magnitude > wide || x.y < -below); if (pts.Count < 12) continue; float Q(Func<Vector3, float> f, float q) { var a = pts.Select(f).OrderBy(x => x).ToArray(); return a[(int)(q * (a.Length - 1))]; }
                var lo = new Vector3(Q(x => x.x, .03f), Q(x => x.y, .015f), Q(x => x.z, .03f)); var hi = new Vector3(Q(x => x.x, .97f), Q(x => x.y, .985f), Q(x => x.z, .97f)); var mid = (lo + hi) / 2; sum.Centre += mid; sum.Size += hi - lo; sum.Radius += Q(x => new Vector2(x.x - mid.x, x.z - mid.z).magnitude, 0.86f); sum.Height += hi.y - lo.y; n++;
            }
            n = Mathf.Max(1, n); return new Fit { Centre = sum.Centre / n, Size = sum.Size / n, Radius = sum.Radius / n, Height = sum.Height / n, Turn = turn };
        }

        static Collider Shape(GameObject go, Part p, Fit f, float shrink)
        {
            go.transform.localPosition = f.Turn * f.Centre; go.transform.localRotation = f.Turn;
            if (p.Box) { var b = go.AddComponent<BoxCollider>(); b.size = Vector3.Scale(f.Size, new Vector3(0.94f, 1.02f, 0.94f)) * shrink; return b; }
            var c = go.AddComponent<CapsuleCollider>(); c.radius = f.Radius * shrink; c.height = Mathf.Max(f.Height * (shrink < 1 ? 0.97f : 1.02f), c.radius * 2.02f); return c;
        }

        public static Hitbox[] Hitboxes(BodyAsset[] bodies, Transform[] bones)
        {
            return Hitboxes(bodies, bones, Parts());
        }
        static Hitbox[] Hitboxes(BodyAsset[] bodies, Transform[] bones, IEnumerable<Part> parts)
        {
            var r = new List<Hitbox>();
            foreach (var p in parts) { var go = new GameObject("Hit_" + bones[p.Bone].name) { layer = Layers.Hitbox }; go.transform.SetParent(bones[p.Bone], false); Shape(go, p, Measure(p, bodies), 1f); var h = go.AddComponent<Hitbox>(); h.Zone = p.Zone; r.Add(h); }
            return r.ToArray();
        }

        static readonly (Bone bone, Bone parent, float mass)[] Limbs =
        {
            (Bone.Hips, Bone.Count, 13), (Bone.Spine1, Bone.Hips, 11), (Bone.Spine2, Bone.Spine1, 15), (Bone.Head, Bone.Spine2, 5),
            (Bone.L_UpperArm, Bone.Spine2, 3), (Bone.L_Forearm, Bone.L_UpperArm, 2.2f), (Bone.R_UpperArm, Bone.Spine2, 3), (Bone.R_Forearm, Bone.R_UpperArm, 2.2f),
            (Bone.L_Thigh, Bone.Hips, 9), (Bone.L_Calf, Bone.L_Thigh, 5), (Bone.R_Thigh, Bone.Hips, 9), (Bone.R_Calf, Bone.R_Thigh, 5)
        };

        public static Ragdoll Ragdoll(GameObject root, BodyAsset[] bodies, Transform[] bones, float mass, bool dressed = false)
        {
            var parts = Parts().ToDictionary(p => (Bone)p.Bone); var rbs = new Dictionary<Bone, Rigidbody>(); var cols = new List<Collider>(); var joints = new List<ConfigurableJoint>();
            foreach (var (bone, parent, m) in Limbs)
            {
                var t = bones[(int)bone]; var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = m * mass; rb.linearDamping = 0.05f; rb.angularDamping = 0.35f; rb.isKinematic = true; rb.maxAngularVelocity = 18f; rbs[bone] = rb;
                void Add(Bone b) { var go = new GameObject("Doll_" + b) { layer = Layers.Ragdoll }; go.transform.SetParent(bones[(int)b], false); var c = Shape(go, parts[b], dressed ? Flesh(parts[b], bodies) : Measure(parts[b], bodies), b is Bone.Spine2 or Bone.Spine1 or Bone.Hips ? 0.80f : 0.84f); c.enabled = false; cols.Add(c); }
                Add(bone); if (bone is Bone.L_Calf) Add(Bone.L_Foot); if (bone is Bone.R_Calf) Add(Bone.R_Foot); if (bone is Bone.L_Forearm) Add(Bone.L_Hand); if (bone is Bone.R_Forearm) Add(Bone.R_Hand);
                if (parent == Bone.Count) continue;
                var j = t.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = rbs[parent]; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.rotationDriveMode = RotationDriveMode.Slerp; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = 0.02f; j.projectionAngle = 5f; j.enablePreprocessing = true;
                var s = bone.ToString()[0] == 'L' ? -1f : 1f; var hingeArm = new Vector3(0.684f * s, 0.715f, 0.144f); var hingeLeg = new Vector3(0.961f, 0.04f * s, -0.275f * s);
                // Bend about each joint's natural axis. Numbers are degrees from the reference pose; positive bends a knee.
                void Lim(Vector3 axis, Vector3 second, float lo, float hi, float y, float z) { j.axis = axis.normalized; j.secondaryAxis = second.normalized; j.lowAngularXLimit = new SoftJointLimit { limit = lo }; j.highAngularXLimit = new SoftJointLimit { limit = hi }; j.angularYLimit = new SoftJointLimit { limit = y }; j.angularZLimit = new SoftJointLimit { limit = z }; }
                switch (bone)
                {
                    case Bone.Spine1: case Bone.Spine2: Lim(Vector3.right, Vector3.up, -14, 24, 14, 12); break;
                    case Bone.Head: Lim(Vector3.right, Vector3.up, -34, 34, 42, 24); break;
                    case Bone.L_UpperArm: case Bone.R_UpperArm: Lim(hingeArm, bones[(int)bone + 1].position - t.position, s < 0 ? -55 : -95, s < 0 ? 95 : 55, 40, 60); break;
                    case Bone.L_Forearm: Lim(hingeArm, bones[(int)bone + 1].position - t.position, -4, 135, 12, 3); break;
                    case Bone.R_Forearm: Lim(hingeArm, bones[(int)bone + 1].position - t.position, -135, 4, 12, 3); break;
                    case Bone.L_Thigh: case Bone.R_Thigh: Lim(hingeLeg, bones[(int)bone + 1].position - t.position, -95, 28, 22, 28); break;
                    default: Lim(hingeLeg, bones[(int)bone + 1].position - t.position, -3, 130, 6, 3); break;
                }
                joints.Add(j);
            }
            var d = root.AddComponent<Ragdoll>(); d.bodies = Limbs.Select(l => rbs[l.bone]).ToArray(); d.joints = joints.ToArray(); d.colliders = cols.ToArray(); d.muscle *= mass; return d;
        }

        // ------------------------------------------------------------ the hound
        static IEnumerable<Part> HoundParts(Func<string, int> b)
        {
            int[] S(params string[] n) => n.Select(b).ToArray();
            yield return new(b("Head"), HitZone.Head, false, b("Jaw"), S("Head", "Jaw", "L_Ear", "R_Ear")); yield return new(b("Neck1"), HitZone.Neck, false, b("Head"), S("Neck1", "Neck2", "Neck")); yield return new(b("Spine2"), HitZone.Chest, true, -1, S("Spine2", "L_Clavicle", "R_Clavicle")); yield return new(b("Spine1"), HitZone.Chest, true, -1, S("Spine1")); yield return new(b("Hips"), HitZone.Stomach, true, -1, S("Hips", "Spine"));
            foreach (var s in new[] { "L_", "R_" }) { yield return new(b(s + "UpperArm"), HitZone.Leg, false, b(s + "Forearm"), S(s + "UpperArm")); yield return new(b(s + "Forearm"), HitZone.Leg, false, b(s + "Paw"), S(s + "Forearm", s + "Hand", s + "Paw")); yield return new(b(s + "Thigh"), HitZone.Leg, false, b(s + "Calf"), S(s + "Thigh")); yield return new(b(s + "Calf"), HitZone.Leg, false, b(s + "Foot"), S(s + "Calf")); yield return new(b(s + "Foot"), HitZone.Leg, false, b(s + "Toe"), S(s + "Foot", s + "Toe")); }
        }
        public static Hitbox[] HoundHitboxes(BodyAsset body, Transform[] bones) => Hitboxes(new[] { body }, bones, HoundParts(n => Array.FindIndex(bones, t => t.name == n)));

        public static Ragdoll HoundRagdoll(GameObject root, BodyAsset body, Transform[] bones)
        {
            int B(string n) => Array.FindIndex(bones, t => t.name == n); var parts = HoundParts(B).ToDictionary(p => p.Bone); var rbs = new Dictionary<int, Rigidbody>(); var cols = new List<Collider>(); var joints = new List<ConfigurableJoint>(); var order = new List<Rigidbody>();
            // Limits: bend about x (lo, hi), then twist and sideways.
            void Add(string bone, string parent, float mass, float lo = 0, float hi = 0, float side = 12)
            {
                var i = B(bone); var t = bones[i]; var rb = t.gameObject.AddComponent<Rigidbody>(); rb.mass = mass; rb.linearDamping = 0.05f; rb.angularDamping = 0.4f; rb.isKinematic = true; rb.maxAngularVelocity = 18f; rbs[i] = rb; order.Add(rb);
                var go = new GameObject("Doll_" + bone) { layer = Layers.Ragdoll }; go.transform.SetParent(t, false); var c = Shape(go, parts[i], Measure(parts[i], new[] { body }), 0.82f); c.enabled = false; cols.Add(c); if (parent == null) return;
                var j = t.gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = rbs[B(parent)]; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.rotationDriveMode = RotationDriveMode.Slerp; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = 0.02f; j.projectionAngle = 5f; j.axis = Vector3.right; j.secondaryAxis = Vector3.up;
                j.lowAngularXLimit = new SoftJointLimit { limit = lo }; j.highAngularXLimit = new SoftJointLimit { limit = hi }; j.angularYLimit = new SoftJointLimit { limit = side }; j.angularZLimit = new SoftJointLimit { limit = side }; joints.Add(j);
            }
            Add("Hips", null, 9); Add("Spine1", "Hips", 7, -22, 22, 14); Add("Spine2", "Spine1", 9, -18, 18, 12); Add("Neck1", "Spine2", 3, -40, 40, 28); Add("Head", "Neck1", 3, -30, 40, 25);
            foreach (var s in new[] { "L_", "R_" }) { Add(s + "UpperArm", "Spine2", 1.6f, -55, 45, 14); Add(s + "Forearm", s + "UpperArm", 1.4f, -80, 30, 5); Add(s + "Thigh", "Hips", 2.2f, -60, 50, 14); Add(s + "Calf", s + "Thigh", 1.4f, -30, 80, 5); Add(s + "Foot", s + "Calf", 0.9f, -70, 30, 5); }
            var d = root.AddComponent<Ragdoll>(); d.bodies = order.ToArray(); d.joints = joints.ToArray(); d.colliders = cols.ToArray(); d.muscle = 120f; d.muscleTime = 0.35f; return d;
        }
    }
}
