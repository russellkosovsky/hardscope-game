using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Looks at a body that has come to rest, from outside, and says what a person would laugh at: hips or chest more than a hand's breadth above what is under them (unless he leans on something), the trunk steep against nothing, a part more than 3 cm in the floor or a wall, a joint bent too far, the head between the feet.
    /// Gone: he fell off the map (into the harbour, off the tower), nobody sees him any more. Stiff, no fault: an arm or a leg that points into the air.
    /// Knows nothing of what Ragdoll thinks of itself. Measured on the shapes physics uses, which are a sixth thinner than the flesh.
    /// </summary>
    public class FallJudge
    {
        public const float Hand = 0.10f, In = 0.03f, Bend = 8f, Folded = 45f, Slope = 42f, Air = 0.4f; const int World = Layers.SightMask | 1 << 16 /* StepEdges */;
        static readonly int[] Limb = { 0, 0, 0, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };      // the bit of _Gone that takes a shape away
        public float Hips, Chest, Deep, Bent, Fold, HeadFeet, Lean, Up, Low; public bool Propped, Gone, Stiff; public string DeepAt = "", BentAt = "", Faults = "", Under_ = "";
        readonly Collider[] _near = new Collider[32]; readonly RaycastHit[] _hits = new RaycastHit[24]; CapsuleCollider _capsule; BoxCollider _box;

        public override string ToString() => $"hips {Hips * 100:0} chest {Chest * 100:0} cm up, lean {Lean:0}{(Propped ? " propped" : "")}, deep {Deep * 100:0.0} {DeepAt}{(Deep > 0.1f ? " under " + Under_ : "")}, bent {Bent:0} {BentAt}, fold {Fold:0}, head to feet {HeadFeet * 100:0}, limb up {Up * 100:0}, lowest {Low * 100:0.0}{(Gone ? " GONE" : "")}{(Stiff ? " STIFF" : "")}";

        public void Look(Ragdoll r)
        {
            if (!_capsule) { var g = new GameObject("FallProbe") { layer = Layers.Interact }; UnityEngine.Object.DontDestroyOnLoad(g); g.transform.position = Vector3.down * 900f; _capsule = g.AddComponent<CapsuleCollider>(); _box = new GameObject("Box") { layer = Layers.Interact }.AddComponent<BoxCollider>(); _box.transform.SetParent(g.transform, false); _capsule.isTrigger = _box.isTrigger = true; }
            Physics.SyncTransforms(); var man = r.bodies.Length == 12; var size = r.bodies[0].transform.lossyScale.y; Vector3 At(int i) => r.bodies[i].worldCenterOfMass; var hips = At(0); var chest = At(2);
            var skin = r.GetComponentInChildren<SkinnedMeshRenderer>(true); var gone = man && skin && skin.sharedMaterial ? (int)skin.sharedMaterial.GetFloat("_Gone") : 0; bool There(int c) => !man || Limb[c] == 0 || (gone >> Limb[c] & 1) == 0;
            Hips = Gap(r.colliders[0]); Chest = Gap(r.colliders[2]); var up = chest - hips; var ground = Physics.Raycast(hips + Vector3.up * 0.1f, Vector3.down, out var g0, 1.2f, World, QueryTriggerInteraction.Ignore) && g0.normal.y > 0.6f ? g0.normal : Vector3.up; Lean = 90f - Vector3.Angle(up, ground); Low = 9f; Deep = 0f; DeepAt = "";
            for (var i = 0; i < r.colliders.Length; i++) { if (!There(i)) continue; var c = r.colliders[i]; var d = Depth(c); if (d > Deep) { Deep = d; DeepAt = c.name.Replace("Doll_", ""); } Low = Mathf.Min(Low, Gap(c)); }
            var flat = new Vector3(up.x, 0, up.z).normalized; Propped = Chest > Hand && Lean > 0f && Hips < 0.2f && Wall(r.colliders[2], flat); Joints(r); Fold = 180f; HeadFeet = 9f; Up = 0f; Gone = Hips > 3f && Chest > 3f;
            if (man)
            {
                var knees = (r.bodies[9].transform.position + r.bodies[11].transform.position) * 0.5f; var joint = (r.bodies[8].transform.position + r.bodies[10].transform.position) * 0.5f; Fold = Vector3.Angle(chest - joint, knees - joint); var lf = r.colliders[12].transform.position; var rf = r.colliders[15].transform.position; HeadFeet = Mathf.Min((At(3) - lf).magnitude, (At(3) - rf).magnitude) / size;
                foreach (var i in new[] { 5, 6, 8, 9, 11, 12, 14, 15 }) if (There(i)) Up = Mathf.Max(Up, Mathf.Max(0f, Gap(r.colliders[i])));
            }
            var f = ""; if (Hips > Hand) f += " hips"; if (Chest > Hand && !Propped) f += " chest"; if (Deep > In) f += " deep"; if (Bent > Bend) f += " bent"; if (Fold < Folded || HeadFeet < 0.35f) f += " folded"; if (Mathf.Abs(Lean) > Slope && !Propped) f += " steep"; if (Low > 0.03f) f += " floats"; Faults = Gone ? "" : f.Trim(); Stiff = !Gone && Up > Air;
        }

        /// <summary>How far a part could fall before something stopped it (below 0: it is in there already).</summary>
        float Gap(Collider c)
        {
            const float lift = 0.25f; var t = c.transform; var s = t.lossyScale.x; RaycastHit h;
            if (c is BoxCollider b) return Physics.BoxCast(t.TransformPoint(b.center) + Vector3.up * lift, b.size * (0.5f * s), Vector3.down, out h, t.rotation, 4f, World, QueryTriggerInteraction.Ignore) ? h.distance - lift : 4f;
            var k = (CapsuleCollider)c; var half = t.up * ((k.height * 0.5f - k.radius) * s); var m = t.TransformPoint(k.center) + Vector3.up * lift; return Physics.CapsuleCast(m + half, m - half, k.radius * s, Vector3.down, out h, 4f, World, QueryTriggerInteraction.Ignore) ? h.distance - lift : 4f;
        }
        bool Wall(Collider c, Vector3 way) { var b = (BoxCollider)c; var t = c.transform; return Physics.BoxCast(t.TransformPoint(b.center) - way * 0.1f, b.size * (0.5f * t.lossyScale.x), way, out _, t.rotation, 0.1f + Hand, World, QueryTriggerInteraction.Ignore); }

        /// <summary>How deep a part is in something: pushed out by the shortest way, or, where it has gone right through the skin of the ground, how far that is above it.</summary>
        float Depth(Collider c)
        {
            var t = c.transform; var s = t.lossyScale.x; int n; Collider probe; Vector3 at; var deep = 0f; Vector3 a, b;
            if (c is BoxCollider x) { _box.size = x.size * s; probe = _box; at = t.TransformPoint(x.center); a = b = at; n = Physics.OverlapBoxNonAlloc(at, _box.size * 0.5f, _near, t.rotation, World, QueryTriggerInteraction.Ignore); }
            else { var k = (CapsuleCollider)c; _capsule.radius = k.radius * s; _capsule.height = k.height * s; probe = _capsule; at = t.TransformPoint(k.center); var half = t.up * ((k.height * 0.5f - k.radius) * s); a = at + half; b = at - half; n = Physics.OverlapCapsuleNonAlloc(a, b, _capsule.radius, _near, World, QueryTriggerInteraction.Ignore); }
            for (var i = 0; i < n; i++) if (Physics.ComputePenetration(probe, at, t.rotation, _near[i], _near[i].transform.position, _near[i].transform.rotation, out _, out var d)) deep = Mathf.Max(deep, d);
            return Mathf.Max(deep, Mathf.Max(Under(a), Under(b)));
        }
        /// <summary>A point under the skin of the ground: there is a face above it, and no underside of a thing between (a table, a floor above).</summary>
        float Under(Vector3 p)
        {
            var n = Physics.RaycastNonAlloc(p + Vector3.up * 1.2f, Vector3.down, _hits, 1.2f, World, QueryTriggerInteraction.Ignore); var best = 0f;
            for (var i = 0; i < n; i++) { var up = _hits[i].point.y - p.y; if (_hits[i].normal.y < 0.3f || up <= best || Physics.Raycast(p, Vector3.up, up - 0.001f, World, QueryTriggerInteraction.Ignore)) continue; best = up; if (up > 0.1f) Under_ = _hits[i].collider.name; } return best;
        }

        /// <summary>Degrees beyond what the joint allows since the moment of death (the pose he died in is always allowed).</summary>
        void Joints(Ragdoll r)
        {
            Bent = 0f; BentAt = ""; foreach (var j in r.joints)
            {
                var f = Vector3.Cross(j.axis, j.secondaryAxis).normalized; var space = Quaternion.LookRotation(f, Vector3.Cross(f, j.axis).normalized); var q = Quaternion.Inverse(space) * (Quaternion.Inverse(j.transform.rotation) * j.connectedBody.transform.rotation) * space; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                var x = 2f * Mathf.Atan2(q.x, q.w) * Mathf.Rad2Deg; var w = q * Quaternion.Inverse(Quaternion.AngleAxis(x, Vector3.right)); float A(float c) => Mathf.Abs(2f * Mathf.Atan2(c, w.w) * Mathf.Rad2Deg);
                var own = Mathf.Max(Mathf.Max(x - j.highAngularXLimit.limit, j.lowAngularXLimit.limit - x), Mathf.Max(A(w.y) - j.angularYLimit.limit, A(w.z) - j.angularZLimit.limit)); if (own > Bent) { Bent = own; BentAt = j.name; }
            }
        }
    }
}
