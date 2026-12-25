using System;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Out of the ground by his own arms, three ways of it: heaves himself over the edge with a wriggle, drags himself out on his belly, or pushes himself up as out of a pool. A hand breaks through first; the feet leave the earth only when the hips are out; the last step is a stumble, and the gait takes over in it.
    /// Killed on the way: he slides back in, hangs over the edge, or falls, by how far out he is.
    /// </summary>
    public sealed class Unearth
    {
        public enum Depth { Buried, Half, Out, Up }
        /// <summary>Seconds until chest and hips are out and until he stands; where the hole is, ahead of or behind the root.</summary>
        sealed class Way { public PoseTable Poses; public float Chest, Hips, Feet, Hole; }
        const float Fade = 0.5f, FallTime = 0.36f;

        // time | hips | turned | bent | looks | left hand | right hand | left foot, toes | right foot, toes
        static readonly Way[] Ways =
        {
            // Heaves: one hand, the other, a wriggle, a pull, a knee over the edge.
            new() { Chest = 1.9f, Hips = 2.3f, Feet = 2.95f, Hole = -0.05f, Poses = new PoseTable(
                new[] { 0f, 0f, -1.45f, -0.05f, 0f, 0f, 0f, 0f, 0f, 0f, -20f, 0f, -0.15f, -0.66f, 0.1f, 0.16f, -0.5f, 0.1f, -0.11f, -2.25f, -0.05f, 30f, 0.11f, -2.25f, -0.05f, 30f },
                new[] { 0.28f, 0.03f, -0.92f, -0.05f, 0f, 4f, 8f, 0f, 6f, 5f, -25f, 0f, -0.16f, -0.34f, 0.1f, 0.22f, 0.17f, 0.06f, -0.11f, -1.72f, -0.05f, 30f, 0.11f, -1.72f, -0.05f, 30f },
                new[] { 0.46f, 0.03f, -0.9f, -0.05f, 0f, 4f, 8f, 0f, 6f, 5f, -25f, 0f, -0.16f, -0.26f, 0.1f, 0.24f, 0.2f, 0.14f, -0.11f, -1.7f, -0.05f, 30f, 0.11f, -1.7f, -0.05f, 30f },
                new[] { 0.62f, 0.03f, -0.88f, -0.05f, 4f, 8f, -5f, 4f, 8f, -4f, -28f, 5f, -0.18f, -0.05f, 0.12f, 0.3f, 0.05f, 0.3f, -0.11f, -1.68f, -0.05f, 30f, 0.11f, -1.68f, -0.05f, 30f },
                new[] { 0.8f, 0f, -0.85f, -0.05f, 4f, -4f, -6f, 4f, -6f, -4f, -28f, -8f, -0.21f, 0.18f, 0.1f, 0.3f, 0.05f, 0.3f, -0.11f, -1.65f, -0.05f, 30f, 0.11f, -1.65f, -0.05f, 30f },
                new[] { 0.98f, 0f, -0.8f, -0.05f, 6f, 0f, 0f, 6f, 0f, 0f, -26f, 0f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.11f, -1.6f, -0.06f, 30f, 0.11f, -1.6f, -0.06f, 30f },
                new[] { 1.2f, 0.05f, -0.72f, -0.06f, 8f, 14f, -7f, 6f, 8f, -6f, -18f, -20f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.11f, -1.52f, -0.08f, 30f, 0.12f, -1.5f, -0.06f, 30f },
                new[] { 1.46f, -0.05f, -0.62f, -0.06f, 10f, -15f, 8f, 8f, -9f, 7f, -14f, 18f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.12f, -1.4f, -0.1f, 30f, 0.12f, -1.38f, -0.1f, 30f },
                new[] { 1.72f, 0.04f, -0.5f, -0.07f, 14f, 11f, -6f, 10f, 7f, -4f, -10f, -8f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.12f, -1.28f, -0.14f, 34f, 0.12f, -1.22f, -0.12f, 30f },
                new[] { 2.1f, 0f, -0.12f, -0.12f, 38f, 0f, 0f, 14f, 0f, 0f, -6f, 0f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.12f, -0.9f, -0.22f, 40f, 0.13f, -0.74f, -0.12f, 34f },
                new[] { 2.35f, 0f, 0.12f, -0.16f, 50f, 0f, 3f, 14f, 0f, 0f, -4f, 0f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.13f, -0.6f, -0.3f, 46f, 0.16f, -0.14f, -0.04f, 26f },
                new[] { 2.58f, 0.02f, 0.28f, -0.15f, 56f, -4f, 4f, 14f, 0f, 0f, -2f, 0f, -0.31f, 0.05f, 0.3f, 0.3f, 0.05f, 0.3f, -0.14f, -0.3f, -0.36f, 52f, 0.17f, 0.1f, 0.12f, 0f },
                new[] { 2.8f, 0.04f, 0.54f, -0.05f, 42f, -6f, 3f, 14f, -4f, 0f, 0f, 0f, -0.24f, 0.46f, 0.26f, 0.33f, 0.3f, 0.32f, -0.15f, 0.08f, -0.34f, 55f, 0.17f, 0.1f, 0.12f, 0f },
                new[] { 3f, 0.03f, 0.71f, 0.05f, 28f, 0f, 0f, 14f, 0f, 0f, 2f, 0f, -0.34f, 0.8f, 0.36f, 0.4f, 0.78f, 0.3f, -0.16f, 0.22f, -0.02f, 25f, 0.17f, 0.1f, 0.12f, 0f },
                new[] { 3.2f, -0.02f, 0.77f, 0.15f, 22f, 4f, -3f, 14f, 0f, 0f, 4f, 0f, -0.4f, 0.98f, 0.42f, 0.4f, 0.92f, 0.34f, -0.16f, 0.1f, 0.34f, 0f, 0.17f, 0.11f, 0.12f, 12f },
                new[] { 3.35f, -0.03f, 0.79f, 0.24f, 20f, 4f, -3f, 14f, 0f, 0f, 4f, 0f, -0.36f, 1f, 0.46f, 0.36f, 0.96f, 0.42f, -0.16f, 0.1f, 0.34f, 0f, 0.17f, 0.15f, 0.06f, 35f }) },
            // Drags himself out along the ground: arm over arm on his belly, then a knee under him.
            new() { Chest = 1.85f, Hips = 2.3f, Feet = 3f, Hole = -0.6f, Poses = new PoseTable(
                new[] { 0f, 0f, -1.45f, -0.66f, 0f, 0f, 0f, 0f, 0f, 0f, -20f, 0f, -0.15f, -0.5f, -0.5f, 0.16f, -0.66f, -0.5f, -0.11f, -2.25f, -0.66f, 30f, 0.11f, -2.25f, -0.66f, 30f },
                new[] { 0.26f, -0.02f, -0.92f, -0.66f, 4f, -4f, -6f, 4f, -4f, -5f, -25f, 0f, -0.2f, 0.17f, -0.5f, 0.18f, -0.3f, -0.48f, -0.11f, -1.75f, -0.68f, 30f, 0.11f, -1.75f, -0.68f, 30f },
                new[] { 0.52f, -0.02f, -0.86f, -0.66f, 10f, -6f, 5f, 8f, -6f, 3f, -28f, -6f, -0.25f, 0.05f, -0.26f, 0.18f, -0.1f, -0.46f, -0.11f, -1.65f, -0.7f, 32f, 0.11f, -1.65f, -0.7f, 32f },
                new[] { 0.72f, 0.02f, -0.78f, -0.66f, 14f, 6f, -4f, 8f, 6f, -3f, -28f, 6f, -0.25f, 0.05f, -0.26f, 0.22f, 0.17f, -0.42f, -0.11f, -1.56f, -0.74f, 34f, 0.12f, -1.56f, -0.74f, 34f },
                new[] { 0.92f, 0.02f, -0.66f, -0.66f, 24f, 8f, -4f, 10f, 6f, -3f, -30f, 6f, -0.25f, 0.05f, -0.26f, 0.27f, 0.05f, -0.1f, -0.11f, -1.42f, -0.8f, 38f, 0.12f, -1.42f, -0.8f, 38f },
                new[] { 1.25f, 0.04f, -0.46f, -0.62f, 42f, 10f, -6f, 10f, 8f, -4f, -34f, -10f, -0.25f, 0.05f, -0.26f, 0.27f, 0.05f, -0.1f, -0.11f, -1.16f, -0.9f, 46f, 0.12f, -1.16f, -0.9f, 46f },
                new[] { 1.45f, 0f, -0.34f, -0.56f, 50f, -6f, 4f, 10f, -6f, 4f, -34f, 8f, -0.3f, 0.2f, 0.02f, 0.27f, 0.05f, -0.1f, -0.12f, -1f, -0.94f, 50f, 0.12f, -1f, -0.94f, 50f },
                new[] { 1.62f, -0.02f, -0.27f, -0.51f, 54f, -8f, 5f, 8f, -6f, 3f, -32f, 8f, -0.29f, 0.05f, 0.22f, 0.27f, 0.05f, -0.1f, -0.12f, -0.9f, -0.96f, 52f, 0.12f, -0.9f, -0.96f, 52f },
                new[] { 1.92f, -0.03f, -0.07f, -0.33f, 65f, -6f, 4f, 4f, -5f, 3f, -34f, -6f, -0.29f, 0.05f, 0.22f, 0.29f, 0.16f, 0.16f, -0.12f, -0.56f, -0.92f, 58f, 0.12f, -0.6f, -0.92f, 58f },
                new[] { 2.1f, -0.02f, 0f, -0.25f, 69f, 4f, -2f, 0f, 0f, 0f, -36f, 0f, -0.29f, 0.05f, 0.22f, 0.28f, 0.05f, 0.4f, -0.12f, -0.42f, -0.86f, 62f, 0.12f, -0.46f, -0.9f, 62f },
                new[] { 2.42f, 0f, 0.15f, -0.1f, 66f, 0f, 0f, -4f, 0f, 0f, -34f, 0f, -0.29f, 0.05f, 0.22f, 0.28f, 0.05f, 0.4f, -0.14f, -0.16f, -0.62f, 60f, 0.13f, -0.2f, -0.74f, 66f },
                new[] { 2.64f, 0.03f, 0.25f, -0.11f, 62f, 0f, -4f, -2f, 0f, 0f, -22f, 0f, -0.29f, 0.05f, 0.22f, 0.28f, 0.05f, 0.4f, -0.17f, 0.1f, -0.16f, 14f, 0.13f, 0.02f, -0.78f, 72f },
                new[] { 2.86f, 0.02f, 0.5f, -0.01f, 47f, 0f, -3f, 0f, 0f, 0f, -12f, 0f, -0.22f, 0.4f, 0.14f, 0.29f, 0.18f, 0.38f, -0.17f, 0.1f, -0.16f, 4f, 0.14f, 0.12f, -0.68f, 66f },
                new[] { 3.05f, 0f, 0.68f, 0.08f, 34f, 0f, 0f, 6f, 0f, 0f, -4f, 0f, -0.34f, 0.72f, 0.34f, 0.38f, 0.7f, 0.4f, -0.17f, 0.1f, -0.16f, 6f, 0.15f, 0.22f, -0.22f, 42f },
                new[] { 3.25f, 0.02f, 0.76f, 0.17f, 24f, -4f, 3f, 12f, 0f, 0f, 2f, 0f, -0.38f, 0.92f, 0.42f, 0.4f, 0.96f, 0.4f, -0.17f, 0.13f, -0.14f, 26f, 0.16f, 0.1f, 0.3f, 0f },
                new[] { 3.4f, 0.03f, 0.79f, 0.24f, 20f, -4f, 3f, 14f, 0f, 0f, 4f, 0f, -0.36f, 0.98f, 0.46f, 0.38f, 1f, 0.44f, -0.17f, 0.17f, -0.04f, 36f, 0.16f, 0.1f, 0.3f, 0f }) },
            // Both arms at once, then up on straight arms as out of a pool, one leg over the edge.
            new() { Chest = 1.7f, Hips = 2f, Feet = 2.65f, Hole = 0f, Poses = new PoseTable(
                new[] { 0f, 0f, -1.45f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -20f, 0f, -0.17f, -0.55f, 0.05f, 0.17f, -0.52f, 0.05f, -0.11f, -2.25f, 0f, 30f, 0.11f, -2.25f, 0f, 30f },
                new[] { 0.28f, 0f, -0.93f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -30f, 0f, -0.21f, 0.17f, 0.03f, 0.21f, 0.14f, 0.03f, -0.11f, -1.73f, 0f, 30f, 0.11f, -1.73f, 0f, 30f },
                new[] { 0.42f, 0f, -0.9f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, -32f, 0f, -0.24f, 0.19f, 0.09f, 0.24f, 0.17f, 0.08f, -0.11f, -1.7f, 0f, 30f, 0.11f, -1.7f, 0f, 30f },
                new[] { 0.58f, 0f, -0.88f, 0f, 4f, 0f, 0f, 4f, 0f, 0f, -35f, 0f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.11f, -1.68f, 0f, 30f, 0.11f, -1.68f, 0f, 30f },
                new[] { 0.85f, 0f, -0.74f, 0f, 4f, 0f, 0f, 4f, 0f, 0f, -40f, 0f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.11f, -1.54f, 0f, 30f, 0.11f, -1.54f, 0f, 30f },
                new[] { 1.08f, 0.06f, -0.64f, 0f, 6f, -14f, 8f, 4f, -8f, 6f, -30f, 14f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.11f, -1.44f, 0f, 30f, 0.12f, -1.42f, 0f, 30f },
                new[] { 1.32f, -0.06f, -0.55f, 0f, 6f, 16f, -9f, 4f, 9f, -6f, -30f, -16f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.12f, -1.34f, 0f, 30f, 0.12f, -1.34f, 0f, 30f },
                new[] { 1.54f, 0.03f, -0.46f, -0.02f, 8f, -6f, 3f, 6f, -4f, 2f, -26f, 4f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.12f, -1.24f, -0.02f, 30f, 0.12f, -1.24f, -0.02f, 30f },
                new[] { 1.9f, 0f, -0.02f, -0.05f, 14f, 0f, 0f, 8f, 0f, 0f, -14f, 0f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.14f, -0.72f, -0.02f, 34f, 0.13f, -0.8f, -0.12f, 36f },
                new[] { 2.08f, 0.02f, 0.1f, -0.07f, 30f, 4f, 0f, 10f, 0f, 0f, -8f, 0f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.24f, -0.22f, 0f, 26f, 0.13f, -0.62f, -0.18f, 40f },
                new[] { 2.28f, 0.03f, 0.2f, -0.06f, 48f, 8f, -2f, 12f, 0f, 0f, -4f, 0f, -0.35f, 0.05f, 0.18f, 0.36f, 0.05f, 0.16f, -0.28f, 0.1f, 0.08f, 0f, 0.14f, -0.4f, -0.22f, 44f },
                new[] { 2.5f, -0.04f, 0.46f, 0f, 42f, 4f, 3f, 12f, 0f, 0f, 0f, 0f, -0.3f, 0.42f, 0.22f, 0.34f, 0.22f, 0.26f, -0.28f, 0.1f, 0.08f, 0f, 0.15f, -0.02f, -0.24f, 48f },
                new[] { 2.7f, -0.04f, 0.66f, 0.06f, 32f, 0f, 2f, 12f, 0f, 0f, 2f, 0f, -0.36f, 0.74f, 0.34f, 0.38f, 0.66f, 0.34f, -0.28f, 0.1f, 0.08f, 0f, 0.17f, 0.22f, -0.06f, 40f },
                new[] { 2.92f, 0.02f, 0.76f, 0.16f, 22f, -4f, 3f, 14f, 0f, 0f, 4f, 0f, -0.4f, 0.96f, 0.42f, 0.42f, 0.92f, 0.36f, -0.28f, 0.12f, 0.08f, 14f, 0.18f, 0.1f, 0.34f, 0f },
                new[] { 3.08f, 0.03f, 0.79f, 0.24f, 20f, -4f, 3f, 14f, 0f, 0f, 4f, 0f, -0.36f, 1f, 0.46f, 0.36f, 0.98f, 0.42f, -0.26f, 0.16f, 0.12f, 34f, 0.18f, 0.1f, 0.34f, 0f }) },
        };
        /// <summary>Dead with only the trunk out: it hangs over the edge, seen from the hole.</summary>
        static readonly float[] Over = { 0f, 0f, -0.07f, -0.04f, 62f, 0f, 6f, 12f, 6f, 6f, 78f, 22f, -0.46f, 0.05f, 0.44f, 0.3f, 0.05f, 0.72f, -0.12f, -0.8f, -0.42f, 55f, 0.13f, -0.76f, -0.46f, 55f };

        readonly float[] _line = new float[PoseTable.Size], _from = new float[PoseTable.Size]; readonly Poser _poser = new(); readonly float[] _height = new float[5]; Way _way = Ways[0]; bool _mirror, _fresh; Vector3 _spot; Quaternion _facing; float _pace = 1f, _run, _t, _drop = -1f, _nextCrumb, _tall;
        /// <summary>The earth gives way: where, how much of it, and whether something came down on it instead of through it.</summary>
        public Action<Vector3, float, bool> Broke;
        public static int Count => Ways.Length;
        public bool Active { get; private set; }
        public bool Sinking => Active && _run < 0f;
        public bool Dropped => _drop >= 0f;
        /// <summary>Ahead of the root (or behind it): where the ground opens.</summary>
        public float Hole => _way.Hole;
        /// <summary>He stands, and the gait is taking over; how much is still left of this.</summary>
        public bool Leaving => Active && _t >= _way.Poses.Length;
        public float Weight => !Active ? 0f : 1f - Mathf.SmoothStep(0f, 1f, (_t - _way.Poses.Length) / Fade);
        public Depth State => !Active || _t >= _way.Feet ? Depth.Up : _t < _way.Chest ? Depth.Buried : _t < _way.Hips ? Depth.Half : Depth.Out;
        /// <summary>Seconds until his hips are out.</summary>
        public float UntilOut => Active ? Mathf.Max(0f, (_way.Hips - _t) / _pace) : 0f;

        /// <summary>Starts under the ground. Returns the seconds until his feet carry him.</summary>
        public float Begin(BodyRig rig, int way, bool mirror, float pace) { _tall = Mathf.Max(0f, rig.Body.joints[(int)Bone.L_UpperArm].y - 1.43f); _way = Ways[way % Ways.Length]; _mirror = mirror; _pace = _run = pace; _t = _nextCrumb = 0f; _drop = -1f; Active = _fresh = true; for (var i = 0; i < _height.Length; i++) _height[i] = -1f; return _way.Poses.Length / pace; }
        public void Stop() { Active = false; _drop = -1f; }
        /// <summary>Dead before his chest was out: the arms go limp and he slides back in.</summary>
        public void Sink() => _run = -Mathf.Max(1.6f, _t / 0.75f);
        /// <summary>Dead with only his chest out: over the edge.</summary>
        public void Drop() { _way.Poses.Read(_t, _from, _mirror); _drop = 0f; }

        /// <summary>Call after the animation. Returns true in the picture in which he is done with it.</summary>
        public bool Apply(BodyRig rig, float paw, float dt)
        {
            if (!Active) return false; if (_fresh) { _fresh = false; _spot = rig.Root.position; _facing = rig.Root.rotation; } _t = Mathf.Max(0f, _t + _run * dt); var over = _t - _way.Poses.Length;
            if (Dropped)
            {
                // As fast as things fall, a small bounce, then still.
                var was = _drop; _drop = Mathf.Min(1.6f, _drop + dt / FallTime); var u = Mathf.Min(1f, _drop); u *= u; var bounce = _drop > 1f ? Mathf.Sin(Mathf.PI * Mathf.Min(1f, (_drop - 1f) / 0.6f)) * 0.03f : 0f; for (var c = 1; c < PoseTable.Columns; c++) _line[c] = Mathf.Lerp(_from[c], Over[c] + (c is PoseTable.Hips + 2 or PoseTable.HandL + 2 or PoseTable.HandR + 2 or PoseTable.FootL + 2 or PoseTable.FootR + 2 ? _way.Hole : 0f), u); _line[PoseTable.GripL] = _line[PoseTable.GripR] = 1f; _line[PoseTable.Turn] -= bounce * 200f;
                _poser.Apply(rig, _line, 1f, paw, 20f); if (was < 1f && _drop >= 1f) Broke?.Invoke(rig[Bone.Spine2].position, 1f, true); return false;
            }
            if (over >= Fade) { Active = false; return true; }
            _way.Poses.Read(_t, _line, _mirror); _line[PoseTable.Hips + 1] -= _tall * (1f - Mathf.SmoothStep(0f, 1f, _t / _way.Hips)); var strain = Mathf.Clamp01(Mathf.Min(_t - 0.6f, _way.Feet - _t) * 4f); _line[PoseTable.Bend + 2] += Mathf.Sin(_t * 43f) * 1.1f * strain; _line[PoseTable.Turn] += Mathf.Sin(_t * 37f + 1f) * 0.8f * strain;      // it takes all he has
            Stay(rig.Root); _poser.Apply(rig, _line, Weight, paw, Mathf.Lerp(10f, 22f, strain)); if (_run > 0f) Watch(rig, dt); return false;
        }

        /// <summary>The owner is off already while the last steps are still being made: hands and feet stay where the ground opened.</summary>
        void Stay(Transform root)
        {
            var by = root.position - _spot; if (by.sqrMagnitude < 1e-6f) return; var turn = Quaternion.Inverse(root.rotation) * _facing; var from = Quaternion.Inverse(root.rotation) * -by / root.localScale.y; var share = Leaving ? Weight : 1f;
            Move(PoseTable.Hips); Move(PoseTable.HandL); Move(PoseTable.HandR); Move(PoseTable.FootL); Move(PoseTable.FootR); void Move(int c) { var p = PoseTable.At(_line, c); p = Vector3.Lerp(p, from + turn * p, share); _line[c] = p.x; _line[c + 1] = p.y; _line[c + 2] = p.z; }
        }

        /// <summary>Hands, crown and feet: where they come through the ground, and where hands come down on it. And as long as he pulls, the edge crumbles.</summary>
        void Watch(BodyRig rig, float dt)
        {
            var ground = rig.Root.position.y; var size = rig.Root.localScale.y;
            for (var i = 0; i < _height.Length; i++)
            {
                var p = rig[i switch { 0 => Bone.L_Hand, 1 => Bone.R_Hand, 2 => Bone.Head, 3 => Bone.L_Foot, _ => Bone.R_Foot }].position; var y = (p.y - ground) / size + (i < 2 ? 0.12f : i == 2 ? 0.16f : -0.02f); var was = _height[i]; _height[i] = y; p.y = ground;
                if (was <= 0f && y > 0f && was > -0.9f) Broke?.Invoke(p, i == 2 ? 1.3f : i < 2 ? 1f : 0.8f, false); else if (i < 2 && was > 0.19f && y <= 0.19f) Broke?.Invoke(p, 0.7f, true);
            }
            if (_t < _nextCrumb || _t < 0.6f || _t > _way.Feet) return; _nextCrumb = _t + 0.14f; var h = rig[Bone.Hips].position; var a = _t * 9.7f; Broke?.Invoke(new Vector3(h.x, ground, h.z) + (rig.Root.right * Mathf.Cos(a) * 0.26f + rig.Root.forward * Mathf.Sin(a) * 0.26f) * size, 0.45f, false);
        }
    }
}
