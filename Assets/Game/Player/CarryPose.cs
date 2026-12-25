using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Something held up in the left hand by its ring, a lantern: the arm is led from the shoulder like the one that drinks (DrinkPose), the fist closes round the ring, and what hangs in it stays plumb and swings after the body. The arm is the one that throws grenades; its other half is hidden.
    /// Places are seen from the eye through the lens of the hands.
    /// </summary>
    public sealed class CarryPose
    {
        static readonly Vector3 Up = new(-0.235f, 0.035f, 0.5f), Below = new(-0.34f, -0.42f, 0.36f), Shoulder = new(-0.24f, -0.27f, -0.05f), Pole = new(-0.6f, -0.8f, -0.1f);
        /// <summary>Where the back of the hand points and where the side of the thumb: palm down, knuckles ahead.</summary>
        static readonly Vector3 Ahead = new Vector3(0.22f, 0.3f, 0.92f).normalized, Thumb = new Vector3(0.95f, 0.1f, -0.25f).normalized;
        const float Closed = 34f; static readonly string[] Names = { "thumb", "point", "middle", "ring", "pink" };

        public Transform Thing { get; private set; } readonly ViewmodelRig _rig; readonly Transform _right, _arm, _elbow, _wrist; readonly Transform[] _fingers = new Transform[15]; readonly Vector3[] _curl = new Vector3[15]; readonly Transform[] _bones = new Transform[18]; readonly Vector3[] _restAt = new Vector3[18]; readonly Quaternion[] _restTurn = new Quaternion[18];
        readonly float _long, _short; readonly Quaternion _wristTurn, _bend; readonly Vector3 _ringToWrist; Vector3 _swing, _speed, _last; bool _first = true; readonly bool _fits;

        public CarryPose(ViewmodelRig rig, Transform thing)
        {
            _rig = rig; Thing = thing; Transform Bone(string n) { foreach (var t in rig.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            _right = Bone("R_arm"); _arm = Bone("L_arm"); _elbow = Bone("L_elbow"); _wrist = Bone("L_wrist"); _fits = _arm && _elbow && _wrist; for (var f = 0; f < 5; f++) for (var j = 0; j < 3; j++) _fits &= _fingers[f * 3 + j] = Bone("L_" + Names[f] + (j + 1)); if (!_fits) return;
            var along = (_fingers[6].position - _wrist.position).normalized; var thumb = Vector3.ProjectOnPlane(_fingers[3].position - _fingers[12].position, along).normalized; var frame = Quaternion.LookRotation(along, Vector3.Cross(along, thumb)); var back = Quaternion.Inverse(frame);
            // The ring lies in the bend of the fingers, between their first and second joints, on the side of the palm.
            var palm = Vector3.Cross(thumb, along); var mid = (_fingers[4].position + _fingers[7].position + _fingers[10].position) / 3f; if (Vector3.Dot((_fingers[8].position - _fingers[6].position), palm) < 0f) palm = -palm; var ring = mid + palm * 0.018f;
            _wristTurn = back * _wrist.rotation; _ringToWrist = back * (_wrist.position - ring); _bend = Quaternion.Inverse(_elbow.rotation) * _wrist.rotation; _long = Vector3.Distance(_arm.position, _elbow.position); _short = Vector3.Distance(_elbow.position, _wrist.position); for (var i = 0; i < 15; i++) { var next = i % 3 < 2 ? _fingers[i + 1].position - _fingers[i].position : _fingers[i].position - _fingers[i - 1].position; _curl[i] = Quaternion.Inverse(_fingers[i].rotation) * Vector3.Cross(next, palm).normalized; }
            _fingers.CopyTo(_bones, 3); _bones[0] = _arm; _bones[1] = _elbow; _bones[2] = _wrist; for (var i = 0; i < 18; i++) { _restAt[i] = _bones[i].localPosition; _restTurn[i] = _bones[i].localRotation; }
        }

        /// <summary>up: 0 out of the picture, 1 held up. drift: the small motions of a body that walks and breathes; turning: degrees a second to the right and up; run: how fast he is, 0 to 1.</summary>
        public void Show(Transform eye, float up, Vector3 drift, Vector2 turning, float run, float dt)
        {
            var k = Curve.InOut(up); var hold = Vector3.Lerp(Below, Up + new Vector3(0.01f, -0.045f, -0.03f) * run, k) + drift; var at = eye.TransformPoint(hold); var body = eye.rotation;
            if (_fits)
            {
                for (var i = 0; i < 18; i++) _bones[i].SetLocalPositionAndRotation(_restAt[i], _restTurn[i]); if (_right) _right.localScale = Vector3.zero;
                var ahead = body * Ahead; var thumb = Vector3.ProjectOnPlane(body * Thumb, ahead).normalized; var frame = Quaternion.LookRotation(ahead, Vector3.Cross(ahead, thumb)); var wrist = at + frame * _ringToWrist; var turn = frame * _wristTurn; var from = eye.TransformPoint(Shoulder); var way = wrist - from; var d = way.magnitude; way /= d; var full = (_long + _short) * 0.995f; if (d > full) { from = wrist - way * full; d = full; }
                var share = (_long * _long - _short * _short + d * d) / (2f * d); var bow = Mathf.Sqrt(Mathf.Max(0f, _long * _long - share * share)); var elbow = from + way * share + Vector3.ProjectOnPlane(eye.TransformDirection(Pole), way).normalized * bow;
                _arm.position = from; _arm.rotation = Quaternion.FromToRotation(_elbow.position - from, elbow - from) * _arm.rotation; _elbow.position = elbow; _elbow.rotation = turn * Quaternion.Inverse(_bend); _elbow.rotation = Quaternion.FromToRotation(_wrist.position - _elbow.position, wrist - _elbow.position) * _elbow.rotation; _wrist.rotation = turn; _wrist.position = wrist;
                for (var i = 0; i < 15; i++) { var f = _fingers[i]; f.rotation = Quaternion.AngleAxis(i < 3 ? Closed * 0.4f : Closed, f.rotation * _curl[i]) * f.rotation; }
            }
            // It hangs plumb, lags behind every step and turn, and swings itself out.
            var pull = new Vector3(-turning.x * 0.055f, 0f, 0f); var moved = _first ? Vector3.zero : (drift - _last) / Mathf.Max(0.004f, dt); _last = drift; _first = false; pull += new Vector3(-moved.x, 0f, -moved.z) * 26f; var step = Mathf.Min(dt, 0.05f); _speed += (pull * 9f - _swing * 46f - _speed * 2.6f) * step; _swing = Vector3.ClampMagnitude(_swing + _speed * step, 28f);
            var level = Quaternion.Euler(0f, eye.eulerAngles.y, 0f); if (Thing) Thing.SetPositionAndRotation(at, level * Quaternion.Euler(_swing.z, 0f, _swing.x) * Quaternion.Euler(0f, 25f, 0f));
        }
    }
}
