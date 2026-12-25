using UnityEngine;

namespace Hardscope
{
    /// <summary>In through a window: hands on the sill, one foot up on it, ducks through under the lintel, the other leg over, and down on the inside. Written for a sill at 0.8 m in a wall of 0.47 m and fitted to any other. The owner carries the root across meanwhile; this keeps hands and feet where they are.</summary>
    public sealed class Vault
    {
        const float Sill = 0.8f, Half = 0.235f, Fade = 0.24f, Over = 0.95f;
        // time | hips | turned | bent | looks | left hand | right hand | left foot, toes | right foot, toes. From the middle of the sill, heights from the floor.
        static readonly PoseTable Poses = new(
            new[] { 0f, 0f, 0.82f, -0.62f, 10f, 0f, 0f, 14f, 0f, 0f, 6f, 0f, -0.26f, 1f, -0.3f, 0.26f, 1.02f, -0.32f, -0.14f, 0.1f, -0.52f, 0f, 0.15f, 0.1f, -0.78f, 6f },
            new[] { 0.2f, 0f, 0.76f, -0.56f, 26f, 0f, 0f, 18f, 0f, 0f, 4f, 0f, -0.3f, 0.855f, -0.12f, 0.28f, 0.855f, -0.12f, -0.14f, 0.1f, -0.52f, 0f, 0.15f, 0.1f, -0.78f, 10f },
            new[] { 0.32f, 0.02f, 0.85f, -0.54f, 34f, 0f, -3f, 18f, 0f, 0f, 3f, 0f, -0.3f, 0.855f, -0.12f, 0.28f, 0.855f, -0.12f, -0.22f, 0.56f, -0.64f, 26f, 0.15f, 0.11f, -0.78f, 24f },
            new[] { 0.44f, 0.03f, 0.98f, -0.45f, 42f, 0f, -4f, 18f, 0f, 0f, 2f, 0f, -0.3f, 0.855f, -0.12f, 0.28f, 0.855f, -0.12f, -0.18f, 1f, -0.36f, 10f, 0.15f, 0.16f, -0.8f, 42f },
            new[] { 0.58f, 0.02f, 1.13f, -0.32f, 54f, 0f, -3f, 16f, 0f, 0f, 0f, 0f, -0.3f, 0.855f, -0.12f, 0.28f, 0.855f, -0.12f, -0.12f, 0.91f, -0.08f, 0f, 0.16f, 0.52f, -0.74f, 60f },
            new[] { 0.78f, 0f, 1.24f, -0.02f, 62f, 0f, 2f, 14f, 0f, 0f, -4f, 0f, -0.32f, 0.855f, 0.16f, 0.28f, 0.855f, -0.12f, -0.12f, 0.91f, -0.08f, 0f, 0.17f, 1.06f, -0.28f, 40f },
            new[] { 0.96f, -0.02f, 1.18f, 0.24f, 58f, 0f, 4f, 14f, 0f, 0f, -4f, 0f, -0.32f, 0.855f, 0.16f, 0.36f, 1f, 0.5f, -0.12f, 0.95f, -0.08f, 16f, 0.17f, 1f, 0.36f, 16f },
            new[] { 1.14f, -0.02f, 0.96f, 0.48f, 48f, 0f, 3f, 14f, 0f, 0f, 0f, 0f, -0.32f, 0.855f, 0.16f, 0.42f, 0.9f, 0.72f, -0.12f, 1.02f, -0.05f, 38f, 0.16f, 0.38f, 0.72f, 6f },
            new[] { 1.3f, 0f, 0.74f, 0.66f, 42f, 0f, 0f, 16f, 0f, 0f, 2f, 0f, -0.38f, 0.8f, 0.52f, 0.42f, 0.8f, 0.86f, -0.13f, 1.04f, 0.32f, 50f, 0.16f, 0.1f, 0.78f, 0f },
            new[] { 1.45f, 0f, 0.72f, 0.8f, 36f, 0f, -2f, 16f, 0f, 0f, 4f, 0f, -0.4f, 0.86f, 0.98f, 0.38f, 0.855f, 1f, -0.15f, 0.42f, 0.72f, 34f, 0.16f, 0.1f, 0.78f, 6f },
            new[] { 1.57f, 0f, 0.78f, 0.94f, 26f, 0f, -2f, 14f, 0f, 0f, 4f, 0f, -0.36f, 0.94f, 1.2f, 0.34f, 0.94f, 1.16f, -0.15f, 0.1f, 1.16f, 0f, 0.16f, 0.12f, 0.8f, 22f });

        readonly float[] _line = new float[PoseTable.Size]; readonly Poser _poser = new(); Vector3 _sill, _way; float _t, _thick, _outside, _inside; bool _mirror;
        public bool Active { get; private set; }
        public float UntilOver => Active ? Mathf.Max(0f, Over - _t) : 0f;

        public float Begin(BodyRig rig, Vector3 sill, Vector3 way, float thick, float outside, float inside, bool mirror) { (_sill, _way, _thick, _outside, _inside, _mirror) = (sill, way, thick, outside, inside, mirror); _t = 0f; Active = true; return Poses.Length; }
        public void Stop() => Active = false;

        public void Apply(BodyRig rig, Transform body, float dt)
        {
            _t += dt; var over = _t - Poses.Length; if (over >= Fade) { Active = false; return; }
            Poses.Read(_t, _line, _mirror); var root = rig.Root; var side = Vector3.Cross(Vector3.up, _way);
            for (var c = PoseTable.Hips; c <= PoseTable.FootR; c += c == PoseTable.Hips ? PoseTable.HandL - PoseTable.Hips : c == PoseTable.FootL ? 4 : 3)
            {
                // From the sill to the world: heights stretch between ground and sill, depths with the wall. Then to the body, which is carried along.
                var p = PoseTable.At(_line, c); var ground = Mathf.Lerp(_outside, _inside, Mathf.InverseLerp(-Half, Half, p.z)); var foot = c >= PoseTable.FootL ? 0.1f : 0f; var y = p.y >= Sill ? _sill.y + p.y - Sill : Mathf.Lerp(ground + foot, _sill.y, (p.y - foot) / (Sill - foot)); if (foot > 0f && p.y < Sill) y = Mathf.Max(y, ground + 0.1f * root.localScale.y);
                var z = Mathf.Abs(p.z) <= Half ? p.z * _thick / (2f * Half) : p.z + Mathf.Sign(p.z) * (_thick * 0.5f - Half); var at = root.InverseTransformPoint(new Vector3(_sill.x, y, _sill.z) + side * p.x + _way * z); _line[c] = at.x; _line[c + 1] = at.y; _line[c + 2] = at.z;
            }
            _line[PoseTable.GripL] = Mathf.Clamp01(1f - Mathf.Abs(root.TransformPoint(PoseTable.At(_line, PoseTable.HandL)).y - _sill.y - 0.055f) * 12f); _line[PoseTable.GripR] = Mathf.Clamp01(1f - Mathf.Abs(root.TransformPoint(PoseTable.At(_line, PoseTable.HandR)).y - _sill.y - 0.055f) * 12f);
            var on = Mathf.SmoothStep(0f, 1f, _t / 0.16f); _poser.Apply(rig, _line, over <= 0f ? on : 1f - Mathf.SmoothStep(0f, 1f, over / Fade), 0f, 16f);
        }
    }
}
