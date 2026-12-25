using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How somebody dies who is too heavy to be thrown about: the last hit jerks him back, his knees give and strike the floor, he folds, lifts his head for one breath, and then he goes over. Until then the body follows a table; the fall itself is physics (Ragdoll), with the speed he has by then.
    /// His hips never rise. Before a wall he kneels a little farther back, and he falls to the side that is free. On stairs nobody kneels: his knees give and he goes down.
    /// </summary>
    public sealed class Collapse
    {
        /// <summary>Seconds after the last hit: both knees are down; the breath is over and he goes over.</summary>
        public const float Knees = 0.48f, Over = 0.93f;
        const float Tips = 0.16f, Giving = 0.3f, Uneven = 0.11f, Room = 1.15f, Long = 3.4f, Ahead = 0.55f; const int Main = (int)Bone.L_Thumb1; static readonly float[] Ways = { 0f, 45f, -45f, 75f, -75f, 110f, -110f, 180f };
        // time | hips | turned | bent | looks | left hand | right hand | left foot, toes | right foot, toes. Metres of a man of normal size from his root.
        static readonly PoseTable Poses = new(
            new[] { 0f, 0f, 0.86f, -0.02f, -3f, 0f, 0f, -10f, 5f, 0f, -16f, 4f, -0.36f, 1.02f, 0.14f, 0.38f, 1.00f, 0.12f, -0.12f, 0.10f, 0.02f, 0f, 0.13f, 0.10f, -0.04f, 0f },
            new[] { 0.11f, 0f, 0.83f, -0.04f, -5f, 2f, 2f, -13f, 8f, 0f, -20f, 8f, -0.40f, 1.02f, 0.18f, 0.42f, 1.00f, 0.15f, -0.12f, 0.10f, 0.01f, 4f, 0.13f, 0.11f, -0.05f, 10f },
            new[] { 0.30f, 0.02f, 0.64f, 0.05f, 4f, 2f, -4f, 6f, 3f, 2f, 4f, 4f, -0.36f, 0.72f, 0.20f, 0.38f, 0.70f, 0.18f, -0.12f, 0.12f, -0.12f, 26f, 0.13f, 0.13f, -0.18f, 34f },
            new[] { 0.43f, 0.02f, 0.475f, 0.09f, 8f, 0f, -5f, 22f, 0f, 2f, 22f, 0f, -0.32f, 0.46f, 0.24f, 0.35f, 0.48f, 0.21f, -0.12f, 0.125f, -0.25f, 50f, 0.13f, 0.13f, -0.26f, 50f },
            new[] { 0.55f, 0f, 0.445f, 0.08f, 9f, 0f, 1f, 33f, 0f, 0f, 40f, 0f, -0.29f, 0.36f, 0.27f, 0.32f, 0.36f, 0.25f, -0.12f, 0.125f, -0.26f, 52f, 0.13f, 0.125f, -0.27f, 52f },
            new[] { 0.76f, 0f, 0.445f, 0.07f, 3f, 0f, 0f, 9f, 0f, 0f, 4f, 0f, -0.31f, 0.44f, 0.08f, 0.34f, 0.44f, 0.08f, -0.12f, 0.125f, -0.26f, 52f, 0.13f, 0.125f, -0.27f, 52f },
            new[] { 1f, 0f, 0.443f, 0.07f, 3f, 0f, 1f, 7f, 0f, 2f, 6f, 0f, -0.31f, 0.43f, 0.07f, 0.34f, 0.43f, 0.07f, -0.12f, 0.125f, -0.26f, 52f, 0.13f, 0.125f, -0.27f, 52f });

        readonly Quaternion[] _from = new Quaternion[Main]; readonly float[] _line = new float[PoseTable.Size]; readonly Poser _poser = new(); Vector3 _hips, _footL, _footR, _slide, _knee; float _t, _top, _back, _until, _floor; bool _down;
        public bool Active { get; private set; }
        /// <summary>Which way he goes over, level.</summary>
        public Vector3 Way { get; private set; }
        /// <summary>In this picture his knees have struck the floor, here.</summary>
        public bool Struck { get; private set; }
        public Vector3 KneesAt => _knee;
        /// <summary>0 at the last hit, 1 when he goes over.</summary>
        public float Share => Mathf.Clamp01(_t / Over);

        /// <summary>From the pose that is on the bones now. going: how he moved, metres a second; he slides on a little. hero: who stands before him; he falls past them, where they see it, not onto their feet.</summary>
        public void Begin(BodyRig rig, Transform body, Vector3 going, Vector3 hero)
        {
            var root = rig.Root; var size = root.lossyScale.y; for (var i = 0; i < Main; i++) _from[i] = rig.bones[i].localRotation; _hips = rig.bones[0].localPosition; _footL = root.InverseTransformPoint(rig[Bone.L_Foot].position); _footR = root.InverseTransformPoint(rig[Bone.R_Foot].position); Active = true; Struck = _down = false;
            // Whoever is bent already or half down goes on from there: up again he never comes.
            _top = _hips.y; _t = 0f; Poses.Read(0f, _line); while (_t < Knees && _line[PoseTable.Hips + 1] > _top + 0.03f) { _t += 0.01f; Poses.Read(_t, _line); }
            var at = body.position; var ahead = Vector3.ProjectOnPlane(body.forward, Vector3.up).normalized; going.y = 0f; var slide = Vector3.ClampMagnitude(going * 0.16f, 0.9f * size); if (slide.sqrMagnitude > 1e-4f) slide = slide.normalized * Mathf.Min(slide.magnitude, Mathf.Max(0f, Free(at, slide.normalized, 1.6f, size) - Ahead * size)); at += slide;
            // Room for knees and head before him, else he goes down so much farther back.
            _back = Mathf.Clamp(Ahead * size - Free(at, ahead, Ahead, size), 0f, 0.5f * size); if (_back > 0f) _back = Mathf.Min(_back, Mathf.Max(0f, Free(at, -ahead, 0.9f, size) - 0.32f * size)); at -= ahead * _back; _slide = root.InverseTransformVector(slide - ahead * _back);
            var low = float.MaxValue; var high = float.MinValue; for (var x = -1; x <= 1; x += 2) for (var z = 0; z < 2; z++) { var y = Under(at + (ahead * (z == 0 ? -0.28f : 0.14f) + body.right * (0.12f * x)) * size, body.position.y, size); low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
            var level = high - low < Uneven * size; _floor = level ? ((low + high) * 0.5f - body.position.y) / size : 0f; _until = level ? Over : Mathf.Max(_t + 0.05f, Giving);
            Way = ahead; var most = 0f; foreach (var a in Ways) { var way = Quaternion.AngleAxis(a, Vector3.up) * ahead; var free = Free(at, way, Room, size); var to = hero - at; to.y = 0f; var on = Vector3.Dot(to, way); if (on > 0f && on < Long * size && (to - way * on).magnitude < 0.9f) free = Mathf.Min(free, 0.3f * size); if (free > most + 0.05f) { most = free; Way = way; } if (free >= Room * size - 0.01f) break; }
        }

        /// <summary>Metres free of walls and furniture that way, at the height of his hips when he kneels and at that of his chest.</summary>
        static float Free(Vector3 at, Vector3 way, float far, float size)
        {
            var r = 0.15f * size; far *= size; var free = far; for (var y = 0.34f; y < 0.8f; y += 0.38f) if (Physics.SphereCast(at + Vector3.up * (y * size) - way * 0.05f, r, way, out var hit, far, Layers.SightMask, QueryTriggerInteraction.Ignore)) free = Mathf.Min(free, hit.distance - 0.05f + r); return Mathf.Max(0f, free);
        }
        /// <summary>Height of the floor there; what is not floor (a table, a ledge) counts as his own.</summary>
        static float Under(Vector3 p, float own, float size) => Physics.Raycast(new Vector3(p.x, own + 0.45f * size, p.z), Vector3.down, out var h, 0.95f * size, StepEdges.Mask, QueryTriggerInteraction.Ignore) && h.normal.y > 0.6f ? h.point.y : own - 0.5f * size;

        /// <summary>One picture further. eyes: where he looks with his last breath. True: from now on he falls.</summary>
        public bool Apply(BodyRig rig, Transform body, Vector3 eyes, float dt)
        {
            _t += dt; Struck = false; var bones = rig.bones; for (var i = 0; i < Main; i++) bones[i].localRotation = _from[i]; bones[0].localPosition = _hips; var root = rig.Root; Poses.Read(_t, _line);
            var sinks = Mathf.SmoothStep(0f, 1f, _t / Knees); var slides = 1f - Mathf.Clamp01(_t / 0.5f); slides = 1f - slides * slides; var by = _slide * slides + Vector3.up * _floor; void Add(int c, Vector3 v) { _line[c] += v.x; _line[c + 1] += v.y; _line[c + 2] += v.z; }
            Add(PoseTable.Hips, by); Add(PoseTable.HandL, by); Add(PoseTable.HandR, by); _line[PoseTable.Hips + 1] = Mathf.Min(_line[PoseTable.Hips + 1], _top);
            // His feet stay where they stood and slide back under him only as his knees come forward.
            Foot(PoseTable.FootL, _footL); Foot(PoseTable.FootR, _footR); void Foot(int c, Vector3 stood) { for (var k = 0; k < 3; k++) _line[c + k] = Mathf.Lerp(stood[k], _line[c + k] + by[k], sinks); }
            var seen = Mathf.SmoothStep(0f, 1f, (_t - 0.55f) / 0.17f); if (seen > 0f) { var to = root.InverseTransformDirection(eyes - rig[Bone.Head].position); var flat = new Vector2(to.x, to.z).magnitude; _line[PoseTable.Look] = Mathf.Lerp(_line[PoseTable.Look], Mathf.Clamp(-Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, -28f, 24f), seen); _line[PoseTable.Look + 1] = Mathf.Lerp(_line[PoseTable.Look + 1], Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -50f, 50f), seen); }
            _poser.Apply(rig, _line, Mathf.SmoothStep(0f, 1f, _t / 0.15f), 0f, Mathf.Lerp(10f, 24f, sinks));
            _knee = (rig[Bone.L_Calf].position + rig[Bone.R_Calf].position) * 0.5f; if (!_down && _t >= Knees - 0.03f) { _down = true; Struck = _until > Knees; }
            // The breath is out: over his knees he begins to go.
            var tip = _t - (_until - Tips); if (tip > 0f)
            {
                var size = root.lossyScale.y; var q = Quaternion.AngleAxis(9f * tip * tip / (Tips * Tips), Vector3.Cross(Vector3.up, Way)); var on = _knee; on.y -= 0.06f * size; var l = rig[Bone.L_Foot]; var r = rig[Bone.R_Foot]; var pl = l.position; var pr = r.position; var ql = l.rotation; var qr = r.rotation; var hips = bones[0];
                hips.SetPositionAndRotation(on + q * (hips.position - on), q * hips.rotation); if (_until > Knees) { Poser.Foot(rig, true, pl); Poser.Foot(rig, false, pr); l.rotation = ql; r.rotation = qr; }
            }
            if (_t < _until) return false; Active = false; return true;
        }
    }
}
