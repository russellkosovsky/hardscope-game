using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// How the right hand drinks: out of the lower right corner to the bottle in the machine, takes it by the neck, brings it up with its label to the eyes, flicks the cap off with the thumb, empties it in three gulps while its bottom
    /// goes up, and throws it aside. The hand is the one that holds a grenade, but here the arm is led from the shoulder: the palm goes where it should, elbow and sleeve follow. Places are seen from the eye through the lens of the hands.
    /// The times stand in Drink.
    /// </summary>
    public sealed class DrinkPose
    {
        /// <summary>Where the palm is, which way the neck points, and which way the wrist lies from the palm.</summary>
        struct Key
        {
            public Vector3 Palm, Neck, Wrist; public Key(Vector3 palm, Vector3 neck, Vector3 wrist) { Palm = palm; Neck = neck.normalized; Wrist = wrist.normalized; }
            public static Key Mix(in Key a, in Key b, float t) => new(Vector3.Lerp(a.Palm, b.Palm, t), Vector3.Slerp(a.Neck, b.Neck, t), Vector3.Slerp(a.Wrist, b.Wrist, t));
        }
        static readonly Key Below = new(new(0.27f, -0.42f, 0.3f), new(0.05f, 1f, 0.1f), new(0.4f, -0.6f, -0.7f)), Look = new(new(0.088f, -0.05f, 0.4f), new(-0.2f, 1f, -0.16f), new(0.66f, -0.45f, -0.6f)),
            Aside = new(new(0.25f, -0.1f, 0.34f), new(-0.1f, 0.75f, -0.6f), new(0.6f, -0.6f, -0.5f)), Gone = new(new(0.5f, -0.36f, 0.36f), new(0.9f, 0.4f, 0.1f), new(0.2f, -0.7f, -0.6f));
        /// <summary>At the mouth it is the lip that stays where it is, while the bottom goes up.</summary>
        static readonly Vector3 Mouth = new(0.02f, -0.128f, 0.12f), Level = new(-0.3f, -0.1f, -0.95f), Tipped = new(-0.2f, -0.78f, -0.6f), Elbow = new(0.85f, -0.5f, 0.15f), Shoulder = new(0.19f, -0.25f, -0.06f), Pole = new(0.55f, -0.85f, -0.1f);
        /// <summary>Longest way from the eye to the palm. Further off it is the picture that fits: the hand covers the bottle.</summary>
        const float Longest = 0.64f, Thin = 0.016f, Label = -126f;
        /// <summary>What the fingers do beyond holding a grenade, degrees per joint: closed round the neck, wide open. Thumb, index, middle, ring, little.</summary>
        static readonly float[] Grip = { 10f, 24f, 20f, 13f, 6f }, Wide = { -30f, -30f, -27f, -24f, -22f }; static readonly string[] Names = { "thumb", "point", "middle", "ring", "pink" };

        public Drink Bottle { get; private set; } public WeaponDef Arms { get; private set; }
        /// <summary>The arm is in the picture.</summary>
        public bool InHand { get; private set; }
        /// <summary>The drink is down: what is left is only for the looks.</summary>
        public bool Down => Bottle && _t >= Drink.Empty;
        /// <summary>Degrees the eyes go along with it, to the right and up: a glance at the bottle, the head back while drinking.</summary>
        public Vector2 Glance { get; private set; }

        float _t; int _done, _gulps; bool _known; ViewmodelRig _rig; Transform _eye, _left, _arm, _elbow, _wrist; readonly Transform[] _fingers = new Transform[15]; readonly Vector3[] _curl = new Vector3[15]; readonly Transform[] _bones = new Transform[18]; readonly Vector3[] _restAt = new Vector3[18]; readonly Quaternion[] _restTurn = new Quaternion[18];
        Key _reach; float _long, _short; Vector3 _palmToWrist; Quaternion _wristTurn, _bend;

        public void Begin(Drink bottle, WeaponDef arms) { Bottle = bottle; Arms = arms; _t = 0f; _done = _gulps = 0; _known = false; _reach = Below; Glance = Vector2.zero; }
        /// <summary>True once: the gun is out of the way, now the arm comes.</summary>
        public bool Step(float dt) { if (!Bottle) return false; _t += dt; return _t >= GunView.Away && !InHand; }
        public void Take(ViewmodelRig rig) { InHand = true; _rig = rig; }
        /// <summary>Broken off, or over. What is still in the hand falls down.</summary>
        public void End() { if (Bottle && _done < 3) { if (_done > 0) Bottle.Throw(_eye ? _eye.TransformDirection(new Vector3(1.9f, -1.7f, 0.3f)) : Vector3.down); else Object.Destroy(Bottle.gameObject); } Bottle = null; InHand = _known = false; _rig = null; Glance = Vector2.zero; }

        /// <summary>Where everything lies in the hand that holds a grenade.</summary>
        void Learn()
        {
            _known = true; Transform Bone(string n) { foreach (var t in _rig.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }
            _left = Bone("L_arm"); _arm = Bone("R_arm"); _elbow = Bone("R_elbow"); _wrist = Bone("R_wrist"); for (var f = 0; f < 5; f++) for (var j = 0; j < 3; j++) _fingers[f * 3 + j] = Bone("R_" + Names[f] + (j + 1));
            var hold = _rig.weaponRoot; var along = (_fingers[6].position - _wrist.position).normalized; var inward = Vector3.ProjectOnPlane(hold.position - (_fingers[3].position + _fingers[12].position) / 2f, along).normalized; var palm = hold.position - inward * Thin; var up = hold.up;
            var frame = Quaternion.LookRotation(Vector3.ProjectOnPlane(_wrist.position - palm, up), up); var back = Quaternion.Inverse(frame); _wristTurn = back * _wrist.rotation; _palmToWrist = back * (_wrist.position - palm); _bend = Quaternion.Inverse(_elbow.rotation) * _wrist.rotation; _long = Vector3.Distance(_arm.position, _elbow.position); _short = Vector3.Distance(_elbow.position, _wrist.position);
            var axis = Vector3.Cross(along, inward).normalized; for (var i = 0; i < 15; i++) { var a = axis; if (i < 3) a = Vector3.Cross(_fingers[2].position - _fingers[1].position, hold.position - _fingers[1].position).normalized; _curl[i] = Quaternion.Inverse(_fingers[i].rotation) * a; }
            _fingers.CopyTo(_bones, 3); _bones[0] = _arm; _bones[1] = _elbow; _bones[2] = _wrist; for (var i = 0; i < 18; i++) { _restAt[i] = _bones[i].localPosition; _restTurn[i] = _bones[i].localRotation; }
            var b = Bottle.transform; b.SetPositionAndRotation(palm, frame * Quaternion.Euler(0f, Label, 0f)); b.SetParent(_wrist, true);
        }

        /// <summary>Poses the arm for this moment. eye: the lens of the hands. see: from the world into its picture. drift: the small motions of a body that walks and breathes.</summary>
        public void Show(Transform eye, System.Func<Vector3, Vector3> see, Vector3 drift)
        {
            _eye = eye;
            // Always from the same resting hand: a clip that holds still does not write the bones again, and every turn would come on top of the last.
            if (!_known) Learn(); else for (var i = 0; i < 18; i++) _bones[i].SetLocalPositionAndRotation(_restAt[i], _restTurn[i]); if (_left) _left.localScale = Vector3.zero;

            // Until the fingers close, the hand goes after the bottle in the machine, wherever the player walks or looks meanwhile.
            var to = Curve.OutCubic((_t - GunView.Away) / (Drink.Taken - 0.03f - GunView.Away)); var glance = Vector2.zero;
            if (_done == 0)
            {
                _reach = Below; if (Bottle.Stands(out var neck, out var up))
                {
                    var at = eye.InverseTransformPoint(see(neck)); if (at.z > 0.12f) { var far = at.magnitude; if (far > Longest) at *= Longest / far; _reach = new Key(at, eye.InverseTransformDirection(up), Shoulder - at); glance = new Vector2(Mathf.Clamp(at.x / at.z * 5f, -1f, 1f), Mathf.Clamp(at.y / at.z * 7f, -2.5f, 0.5f)); }
                }
            }
            var lift = Curve.Window(_t, Drink.Taken + 0.03f, Drink.Taken + 0.27f); var sip = Curve.Window(_t, Drink.Opened + 0.07f, Drink.Gulps[0] - 0.02f); var tip = Curve.Window(_t, Drink.Gulps[0] - 0.05f, Drink.Empty); var off = Curve.Window(_t, Drink.Empty, Drink.Thrown); var gone = Curve.Window(_t, Drink.Thrown - 0.04f, Drink.Length);
            var k = Key.Mix(Below, _reach, to); k.Palm += new Vector3(0.05f, -0.01f, -0.05f) * (to * (1f - to) * 4f);      // round the front of the neck, not through it
            k = Key.Mix(k, Look, lift); k.Palm += new Vector3(0.02f, -0.03f, 0f) * (lift * (1f - lift) * 4f); var pour = Vector3.Slerp(Level.normalized, Tipped.normalized, tip); k = Key.Mix(k, new Key(Mouth - pour * Bottle.Lip, pour, Elbow), sip); k = Key.Mix(Key.Mix(k, Aside, off), Gone, gone * gone);
            foreach (var g in Drink.Gulps) if (_t > g) k.Palm += new Vector3(0f, 0.006f, -0.004f) * (Mathf.Exp(-(_t - g) * 11f) * Mathf.Sin((_t - g) * 30f));
            var pop = _t - Drink.Opened; if (pop > 0f) k.Palm += new Vector3(-0.004f, -0.01f, 0f) * (Mathf.Exp(-pop * 14f) * Mathf.Sin(pop * 34f)); k.Palm += drift;
            Glance = glance + new Vector2(0f, 2.2f) * (Curve.Window(_t, Drink.Gulps[0] - 0.08f, Drink.Gulps[1]) * (1f - off));

            // Shoulder, elbow, wrist.
            var frame = eye.rotation * Quaternion.LookRotation(Vector3.ProjectOnPlane(k.Wrist, k.Neck), k.Neck); var wrist = eye.TransformPoint(k.Palm) + frame * _palmToWrist; var turn = frame * _wristTurn; var from = eye.TransformPoint(Shoulder); var way = wrist - from; var d = way.magnitude; way /= d;
            var full = (_long + _short) * 0.995f; var sleeve = 0f; if (d > full) { sleeve = d - full; from = wrist - way * full; d = full; } var share = (_long * _long - _short * _short + d * d) / (2f * d); var bow = Mathf.Sqrt(Mathf.Max(0f, _long * _long - share * share)); var elbow = from + way * share + Vector3.ProjectOnPlane(eye.TransformDirection(Pole), way).normalized * bow;
            // Further than an arm is long: the sleeve gives, so that its end stays out of the picture.
            _arm.position = from; _arm.rotation = Quaternion.FromToRotation(_elbow.position - from, elbow - from) * _arm.rotation; _arm.position = from - way * sleeve - eye.up * (sleeve * 0.5f); _elbow.position = elbow; _elbow.rotation = turn * Quaternion.Inverse(_bend); _elbow.rotation = Quaternion.FromToRotation(_wrist.position - _elbow.position, wrist - _elbow.position) * _elbow.rotation; _wrist.rotation = turn;

            // Fingers: open on the way there, closed round the neck, open again to let go. The thumb has the cap to do.
            var shut = Mathf.Min(Curve.Window(_t, Drink.Taken - 0.09f, Drink.Taken + 0.02f), 1f - Curve.Window(_t, Drink.Thrown - 0.03f, Drink.Thrown + 0.05f)); var flick = Curve.Window(_t, Drink.Opened - 0.12f, Drink.Opened - 0.02f) - Curve.Window(_t, Drink.Opened, Drink.Opened + 0.035f) * 2.2f + Curve.Window(_t, Drink.Opened + 0.06f, Drink.Opened + 0.2f) * 1.2f;
            for (var i = 0; i < 15; i++) { var f = _fingers[i]; var bend = Mathf.Lerp(Wide[i / 3], Grip[i / 3], shut) + (i < 3 ? flick * 22f : 0f); f.rotation = Quaternion.AngleAxis(bend, f.rotation * _curl[i]) * f.rotation; }

            if (_done == 0 && _t >= Drink.Taken) { _done = 1; Bottle.Take(); } if (_done == 1 && _t >= Drink.Opened) { _done = 2; Bottle.Open(); }
            if (_done == 2) Bottle.Left(1f - Curve.Window(_t, Drink.Gulps[0] - 0.03f, Drink.Empty + 0.02f)); if (_done == 2 && _t >= Drink.Thrown) { _done = 3; Bottle.Throw(eye.TransformDirection(new Vector3(2.3f, 1.1f, 1.5f))); }
        }

        /// <summary>True in the picture in which he swallows.</summary>
        public bool Gulp() { if (!InHand || _gulps >= Drink.Gulps.Length || _t < Drink.Gulps[_gulps]) return false; Bottle.Gulp(_gulps++); return true; }
    }
}
