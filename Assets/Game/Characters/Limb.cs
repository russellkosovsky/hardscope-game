using UnityEngine;

namespace Hardscope
{
    /// <summary>Two-bone reach for arms and legs. Works in world space and keeps each bone's roll sensible.</summary>
    public static class Limb
    {
        /// <summary>Puts the tip joint at target, bending toward pole. b hangs on a, c on b. hinge = bend axis of the limb in the bones' own (reference) space.</summary>
        public static void Reach(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole, Vector3 hinge, float weight = 1f)
        {
            if (weight <= 0.001f) return;
            // Every question for a place in the world walks up the whole limb, back and hips: ask once for each bone, and write turns against the parent.
            a.GetPositionAndRotation(out var pa, out var ra); b.GetPositionAndRotation(out var pb, out var rb); c.GetPositionAndRotation(out var pc, out var rc); if (weight < 1f) target = Vector3.Lerp(pc, target, weight);
            var l1 = (pb - pa).magnitude; var l2 = (pc - pb).magnitude; var v = target - pa; var d = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f); var u = v.normalized;
            var bend = pole - pa; bend -= u * Vector3.Dot(bend, u); if (bend.sqrMagnitude < 1e-6f) bend = pb - pa - u * Vector3.Dot(pb - pa, u); bend.Normalize();
            var cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d); var sin = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos)); var nb = pa + (u * cos + bend * sin) * l1; var nc = pa + u * d; var ha = ra * hinge;
            var axis = Vector3.Cross(nb - pa, nc - nb); if (axis.sqrMagnitude < 1e-8f) axis = ha;
            // Both bones turn as a frame (direction + hinge), so the elbow or knee never twists.
            var na = Frame(nb - pa, axis) * Quaternion.Inverse(Frame(pb - pa, ha)) * ra; var nbR = Frame(nc - nb, axis) * Quaternion.Inverse(Frame(pc - pb, rb * hinge)) * rb;
            a.localRotation = a.localRotation * Quaternion.Inverse(ra) * na; b.localRotation = Quaternion.Inverse(na) * nbR; c.localRotation = Quaternion.Inverse(nbR) * rc;
        }
        /// <summary>
        /// Where an elbow goes that spares the wrist: from its natural place it turns about the line from shoulder to hand only as far as it must for the wrist to bend no more than so many degrees, at most 75, and never into the trunk.
        /// l1, l2: upper arm and forearm. along: from wrist to knuckles. spine, up: a line through the trunk; clear: how far from it an elbow stays. Returns the direction the elbow points in; arm: from there to the wrist.
        /// </summary>
        public static Vector3 Ease(Vector3 shoulder, Vector3 wrist, float l1, float l2, Vector3 pole, Vector3 along, float most, Vector3 spine, Vector3 up, float clear, out Vector3 arm)
        {
            var v = wrist - shoulder; var d = v.magnitude; var u = v / d; d = Mathf.Clamp(d, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f); v = u * d; var from = (pole - u * Vector3.Dot(pole, u)).normalized; var side = Vector3.Cross(u, from);
            var cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d); var rest = v - u * (cos * l1); var radius = Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos)) * l1; var middle = shoulder + v - rest - spine; middle -= up * Vector3.Dot(middle, up); var a = 0f;
            // How straight the wrist is (cosine times l2), and how far the elbow is from the spine, with the elbow turned by so many radians.
            float s0 = Vector3.Dot(rest, along), sf = Vector3.Dot(from, along) * radius, ss = Vector3.Dot(side, along) * radius, want = Mathf.Cos(most * Mathf.Deg2Rad) * l2; float Straight(float t) => s0 - sf * Mathf.Cos(t) - ss * Mathf.Sin(t);
            Vector3 f = (from - up * Vector3.Dot(from, up)) * radius, g = (side - up * Vector3.Dot(side, up)) * radius; float Room(float t) => (middle + f * Mathf.Cos(t) + g * Mathf.Sin(t)).magnitude;
            var last = Straight(0f); if (last < want)
            {
                var to = v - along * l2; var all = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(side, to), Vector3.Dot(from, to)), -1.31f, 1.31f); var room = Room(0f);
                for (var k = 1; k <= 4; k++)
                {
                    var t = all * k / 4f; var now = Straight(t); var left = Room(t); var stop = 1f; if (now >= want) stop = (want - last) / Mathf.Max(1e-4f, now - last); if (left < clear && left < room) stop = Mathf.Min(stop, Mathf.Clamp01((room - clear) / (room - left)));
                    a = all * (k - 1 + stop) / 4f; if (stop < 1f) break; last = now; room = left;
                }
            }
            var way = from * Mathf.Cos(a) + side * Mathf.Sin(a); arm = rest - way * radius; return way;
        }
        /// <summary>
        /// Shoulder, elbow and wrist in one go, each bone read and set once: twelve soldiers do this all the time. from: the shoulder. l1, l2: upper arm and forearm. way: where the elbow points. hand: how the hand's bone turns.
        /// The forearm shares part of the wrist's roll, as a real one does. Bones are unturned in the reference pose, so where the next joint lies in a bone's own space says how the bone lies.
        /// </summary>
        public static void Arm(Transform a, Transform b, Transform c, Vector3 from, float l1, float l2, Vector3 target, Quaternion hand, Vector3 way, Vector3 hinge, float share)
        {
            var v = target - from; var d = Mathf.Clamp(v.magnitude, Mathf.Abs(l1 - l2) + 0.001f, (l1 + l2) * 0.999f); var u = v.normalized; way -= u * Vector3.Dot(way, u); if (way.sqrMagnitude < 1e-6f) way = Vector3.Cross(u, Vector3.right); way.Normalize();
            var cos = (l1 * l1 + d * d - l2 * l2) / (2f * l1 * d); var elbow = (u * cos + way * Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos))) * l1; var fore = u * d - elbow; var axis = Vector3.Cross(elbow, fore);
            var upper = Frame(elbow, axis) * Quaternion.Inverse(Frame(b.localPosition, hinge)); var lower = Frame(fore, axis) * Quaternion.Inverse(Frame(c.localPosition, hinge));
            fore /= l2; var roll = hand * Quaternion.Inverse(lower); var twist = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(roll.x * fore.x + roll.y * fore.y + roll.z * fore.z, roll.w) * Mathf.Rad2Deg); a.rotation = upper; b.rotation = Quaternion.AngleAxis(twist * share, fore) * lower; c.rotation = hand;
        }
        static Quaternion Frame(Vector3 dir, Vector3 hinge) => Quaternion.LookRotation(dir, Vector3.Cross(dir, hinge));
    }
}
