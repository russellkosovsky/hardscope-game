using UnityEngine;

namespace Hardscope
{
    /// <summary>The gun in a soldier's hands: where it lies in the shoulder, and what each hand does at it.</summary>
    public partial class SoldierBody
    {
        float _bow, _loading; Quaternion _arms; Vector3 _spine, _spineUp; bool _bolting;

        /// <summary>High and low are aimed with the whole body, so that stock, cheek and hands stay together as they are level: the back takes a good half of the angle, more of it when it gets steep. Degrees, down +.</summary>
        static float Bend(float pitch) { var u = Mathf.Clamp01((Mathf.Abs(pitch) - 25f) / 55f); return Mathf.Clamp(pitch, -85f, 85f) * 0.55f + (pitch > 0f ? 18f : -6f) * u * u; }

        /// <summary>The hips' part of it: they tip, go forward under a man who leans back and back behind one who bends down, and the knees give. The feet stay. False: nothing to do. tilt: how they tip.</summary>
        bool Bow(float pitch, Quaternion yaw, float free, float dt, ref Vector3 push, out Quaternion tilt)
        {
            tilt = Quaternion.identity; _bow = _posed ? Smooth.Damp(_bow, pitch, 0.05f, dt) : pitch; var bend = Bend(_bow); _arms = yaw * Quaternion.Euler(Mathf.Lerp(Bend(pitch), pitch, 0.5f) * (1f - _sprintWeight), 0f, 0f); if (free < 0.01f || Mathf.Abs(_bow) < 0.5f) return false;
            var size = rig.Root.localScale.x; var high = Mathf.InverseLerp(0.5f, 0.85f, (rig[Bone.Hips].position.y - transform.position.y) / size); var steep = Mathf.SmoothStep(0f, 1f, (Mathf.Abs(_bow) - 15f) / 65f);
            push += (yaw * new Vector3(0f, 0f, -0.21f * Mathf.Sin(bend * Mathf.Deg2Rad)) * Mathf.Lerp(0.6f, 1f, high) + Vector3.down * (0.09f * steep * high)) * (size * free); tilt = yaw * Quaternion.Euler(bend * (bend > 0f ? 0.45f : 0.25f) * free, 0f, 0f) * Quaternion.Inverse(yaw); return true;
        }

        void PlaceGun(Quaternion aimRot, Quaternion yaw, float toss, float reload)
        {
            var size = rig.Root.localScale.x; var head = rig[Bone.Head]; var eye = head.position + head.rotation * new Vector3(0.032f, 0.086f, 0.095f) * size; var chest = rig[Bone.Spine2].position;
            var pitch = Mathf.DeltaAngle(0, aimRot.eulerAngles.x); var bodyAim = yaw * Quaternion.Euler(pitch * 0.85f, 0, 0);
            // Muzzle a little down while he only carries it, level as soon as he shoots. A stock stays in the shoulder either way: the gun turns about its butt.
            _level = Smooth.Damp(_level, Time.time < _levelUntil ? 1f : 0f, 0.04f, Time.deltaTime); var ready = Quaternion.Slerp(bodyAim * Quaternion.Euler(_hold.readyEuler), aimRot, _level); var sight = _hold.aimed * size; var stock = _hold.butt.z < 0f;
            var high = (rig[Bone.L_UpperArm].position + rig[Bone.R_UpperArm].position) * 0.5f - chest; var held = chest + high + bodyAim * (_hold.ready * size - Quaternion.Inverse(yaw * Quaternion.Euler(Bend(pitch), 0f, 0f)) * high);      // it swings about the shoulders
            if (stock) { var pocket = Pocket; held = Vector3.Lerp(pocket - ready * _hold.butt, held, _proneWeight); sight.z = Mathf.Min(sight.z, Vector3.Dot(pocket - eye, aimRot * Vector3.forward) - _hold.butt.z); }
            var up = eye + aimRot * sight;
            if (stock && _aimWeight > 0.01f)
            {
                // To the eye: the shoulder comes up to the butt, the gun sinks into it the rest of the way, and the cheek comes down after the gun.
                var butt = up + aimRot * _hold.butt; Shoulder(butt, 36f * _aimWeight * (1f - _proneWeight)); var give = Vector3.ProjectOnPlane(Pocket - butt, aimRot * Vector3.forward) * (0.6f * (1f - _proneWeight)); up += give; var neck = rig[Bone.Neck]; var look = head.rotation;
                neck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(eye - neck.position, eye + give - neck.position), 22f), _aimWeight) * neck.rotation; head.rotation = look;
            }
            var pos = Vector3.Lerp(held, up, _aimWeight); var rot = Quaternion.Slerp(ready, aimRot, _aimWeight);
            if (!stock)
            {
                // Arms are only so long: high and low the gun comes back to him along the barrel. The left shoulder goes along a little.
                var back = Mathf.Max(Far(Bone.R_UpperArm, _gun.rightHandGrip, 0f), Far(Bone.L_UpperArm, _gun.leftHandGrip, 0.08f * size)); pos -= rot * new Vector3(0f, 0f, back);
                float Far(Bone upper, Transform grip, float more)
                {
                    if (!grip) return 0f; var v = pos + rot * grip.localPosition - rig[upper].position; var b = Vector3.Dot(v, rot * Vector3.forward); var far = 0.97f * size * (rig[upper + 1].localPosition.magnitude + rig[upper + 2].localPosition.magnitude) + more; var c = v.sqrMagnitude - far * far; return c > 0f ? b - Mathf.Sqrt(Mathf.Max(0f, b * b - c)) : 0f;
                }
            }
            if (_sprintWeight > 0.001f)
            {
                var s = Mathf.Cos((_phase - FootHold.Mid) * Mathf.PI * 2f - 2.2f); var c = rig[Bone.Spine2].rotation; var side = Quaternion.Euler(0, c.eulerAngles.y, 0);
                pos = Vector3.Lerp(pos, chest + side * (_hold.sprint * size + new Vector3(s * 0.035f, Mathf.Abs(s) * -0.02f, s * 0.02f)), _sprintWeight); rot = Quaternion.Slerp(rot, side * Quaternion.Euler(_hold.sprintEuler + new Vector3(0, s * 7f, s * 4f)), _sprintWeight);
            }
            _loading = 0f; if (reload >= 0f && _swap != null)
            {
                // In to the chest, the stock under his arm, the muzzle a little up and to his left; and it gives when the new magazine is pushed home.
                var k = _loading = Between(reload * _reloadFor, 0f, 0.24f) * Between((1f - reload) * _reloadFor, 0f, 0.28f); var front = yaw * Quaternion.Euler(Bend(pitch) * 0.85f, 0f, 0f); pos = Vector3.Lerp(pos, chest + front * (_hold.load * size), k); rot = Quaternion.Slerp(rot, front * Quaternion.Euler(_hold.loadEuler), k);
                if (_doing is { Back: > 0f }) { var push = Mathf.Max(0f, 1f - Mathf.Abs((_workAt - _doing.Back) * _doing.Seconds - 0.03f) / 0.09f); pos += rot * new Vector3(0f, 0.016f, 0.004f) * push; rot *= Quaternion.Euler(-3f * push, 0f, 0f); }
            }
            if (_doing != null)
            {
                var v = _work.Sway; rot *= Quaternion.AngleAxis(v.magnitude * (reload >= 0 ? 1f : 0.45f), v); if (reload >= 0 && _swap == null) pos += yaw * new Vector3(-0.03f, -0.03f, 0.01f) * Hump(reload, 0.5f, 0.12f);
            }
            if (toss >= 0) { var r = _toss.Arm; var low = chest + yaw * new Vector3(0.24f, -0.16f, 0.24f) * size; pos = Vector3.Lerp(pos, low, r * 0.8f); rot = Quaternion.Slerp(rot, yaw * Quaternion.Euler(-24f, -14f, 12f), r * 0.8f); }
            if (_blow.Busy) Strike(ref pos, ref rot, size);
            pos -= rot * new Vector3(0, 0, Mathf.Clamp(_kick.Value.z, -0.03f, stock ? 0.04f : 0.12f)); rot *= Quaternion.Euler(-_kick.Value.y * 0.6f, _kick.Value.x * 0.3f, _kick.Value.x * 0.6f);
            if (!stock) pos += _fly.Gun; rot *= Quaternion.Euler(_fly.Muzzle); if (_climb.Busy) _climb.Lay(ref pos, ref rot);
            if (!_hurt.Still) { pos += transform.rotation * _hurt.Right; rot *= Quaternion.Euler(_hurt.Gun); }
            _gun.transform.SetPositionAndRotation(pos, rot);
        }

        void Hands(Quaternion yaw, float toss, float reload)
        {
            var g = _gun.transform; var size = rig.Root.localScale.x; _spine = rig[Bone.Spine1].position; _spineUp = (rig[Bone.Neck].position - _spine).normalized;
            Quaternion rq; Vector3 rp; if (_gun.rightHandGrip) { rp = _gun.rightHandGrip.position; rq = _gun.rightHandGrip.rotation; } else { rp = g.TransformPoint(new Vector3(0.012f, -0.028f, -0.082f)); rq = g.rotation * Quaternion.LookRotation(new Vector3(-0.06f, 0.05f, 1f), new Vector3(1f, 0.25f, 0.05f)); }
            if (_right != null) { rp = g.TransformPoint(_rightWork.Hand); rq = g.rotation * _rightWork.Turn; }
            var chest = rig[Bone.Spine2]; var rs = rig[Bone.R_UpperArm]; if (_hold.butt.z < 0f && !_climb.Busy) Shoulder(g.TransformPoint(_hold.butt), 30f * Mathf.Clamp01(1f - _sprintWeight * 2f) * (1f - _aimWeight) * (1f - _proneWeight) * (1f - _loading)); Shrug(Bone.R_Clavicle, rs, rp, size);
            var prone = _proneWeight; Arm(Bone.R_UpperArm, rp, rq, Elbow(_arms * Vector3.Lerp(new Vector3(0.30f, -0.45f, -0.10f), new Vector3(0.5f, -0.35f, 0.15f), prone), 1f), RightElbow, RightHandRef, _right != null);

            Quaternion lq; Vector3 lp; if (_gun.leftHandGrip) { lp = _gun.leftHandGrip.position; lq = _gun.leftHandGrip.rotation; } else { lp = g.TransformPoint(new Vector3(-0.045f, -0.05f, 0.26f)); lq = g.rotation * Quaternion.LookRotation(new Vector3(0.45f, 0.35f, 0.82f), new Vector3(-0.35f, -0.9f, 0.3f)); }
            var body = Quaternion.Euler(0, chest.eulerAngles.y, 0);
            if (_blade || _blow.Busy && !TwoHands)
            {
                if (_blade) { lp = chest.position + yaw * new Vector3(-0.10f, -0.06f, 0.34f) * size; lq = yaw * Quaternion.LookRotation(new Vector3(0.25f, 0.75f, 0.6f), new Vector3(-0.3f, -0.55f, 0.8f)); }      // free hand up in a guard
                if (_blow.Busy) { var k = Between(_blow.Time, 0.06f, 0.15f) * (1f - Between(_blow.Time, 0.28f, 0.45f)); lp = Vector3.Lerp(lp, _blow.Skin(size) + _blow.Front * new Vector3(-0.17f, 0.10f, -0.05f + 0.05f * _blow.Press) * size, k); lq = Quaternion.Slerp(lq, _blow.Front * Quaternion.LookRotation(new Vector3(0.25f, 0.8f, 0.5f), new Vector3(-0.1f, 0.5f, -0.86f)), k); }      // and at his vest
            }
            else if (_doing is { Right: false })
            {
                var home = lp; var hq = lq; lp = g.TransformPoint(_work.Hand); lq = g.rotation * _work.Turn;
                if (_swap != null)
                {
                    // The old magazine goes to the vest and a new one comes from there, both in his hand.
                    var u = Mathf.InverseLerp(_doing.Leave, _doing.Back, _workAt); var away = _mag is { Falls: true } ? Between(_workAt, 0f, _doing.Leave * 2.4f) * (1f - Between(u, 0.5f, 0.85f)) : Between(u, 0.08f, 0.44f) * (1f - Between(u, 0.56f, 0.9f)); if (_doing.Back <= 0f) away = 0f;
                    var vest = body * Quaternion.Euler(Bend(Pitch), 0f, 0f); lp = Vector3.Lerp(lp, chest.position + vest * new Vector3(-0.14f, -0.14f - 0.05f * Hump(u, 0.5f, 0.12f), 0.15f) * size, away); lq = Quaternion.Slerp(lq, vest * Quaternion.LookRotation(new Vector3(0.45f, -0.55f, 0.70f), new Vector3(-0.1f, 0.8f, 0.55f)), away);
                    var k = Between(Mathf.Min(reload, 1f - reload) * _reloadFor, 0f, 0.15f); lp = Vector3.Lerp(home, lp, k); lq = Quaternion.Slerp(hq, lq, k);
                }
                else if (reload >= 0)
                {
                    // Each round comes out of the pouch on the vest.
                    var pouch = chest.position + body * new Vector3(-0.10f, -0.30f, 0.17f) * size; lp = Vector3.Lerp(lp, pouch, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.09f, -0.16f, _work.Hand.y))); if (_doing == _feedIn) { var k = Mathf.SmoothStep(0, 1, reload * _reloadFor / 0.12f); lp = Vector3.Lerp(home, lp, k); lq = Quaternion.Slerp(hq, lq, k); }
                }
            }
            var ls = rig[Bone.L_UpperArm]; if (toss >= 0) { lp = Vector3.Lerp(lp, ls.position + yaw * _toss.Hand * size, _toss.Arm); lq = Quaternion.Slerp(lq, yaw * Quaternion.Euler(-_toss.Wrist, 0f, 0f), _toss.Arm); }
            if (_climb.Busy) _climb.Palm(ref lp, ref lq);
            // A reload cut short by a shot: the hand comes back quickly, but it comes.
            if (_cut) { _cut = false; _slip = 1f; } if (_slip > 0f) { lp = Vector3.Lerp(lp, g.TransformPoint(_slipAt), _slip); lq = Quaternion.Slerp(lq, g.rotation * _slipTurn, _slip); _slip = Mathf.MoveTowards(_slip, 0f, Time.deltaTime / 0.14f); } else if (reload >= 0) { _slipAt = g.InverseTransformPoint(lp); _slipTurn = Quaternion.Inverse(g.rotation) * lq; }
            if (!_hurt.Still) lp += transform.rotation * _hurt.Left;
            Shrug(Bone.L_Clavicle, ls, lp, size);
            Arm(Bone.L_UpperArm, lp, lq, Elbow(_arms * Vector3.Lerp(new Vector3(-0.22f, -0.5f, 0.02f), new Vector3(-0.5f, -0.35f, 0.15f), prone), -1f), LeftElbow, LeftHandRef, _doing != null || toss >= 0f); _leftWant = lp + lq * Vector3.forward * (Wrist * size); _rightWant = rp + rq * Vector3.forward * (Wrist * size); if (_mag != null) Carry(reload);
        }

        bool TwoHands => _def && _def.weaponClass is not (WeaponClass.Pistol or WeaponClass.Melee);
        /// <summary>Hips and legs of a blow: the hips go at the man and drop, the right side ahead, and one long step carries them.</summary>
        void Lunge()
        {
            var b = _blow; var size = rig.Root.localScale.x; var far = Mathf.Clamp01(b.Gap / size); var hips = rig[Bone.Hips]; var step = Stride.Of(rig); var push = b.Way * (b.Gap * b.Drive) + Vector3.down * ((0.05f + (TwoHands ? 0.05f : 0.13f) * far) * size * b.Drive);
            hips.SetPositionAndRotation(hips.position + push, b.Front * Quaternion.Euler(9f * b.Drive, -22f * b.Drive + 10f * b.Wind, 0f) * Quaternion.Inverse(b.Front) * hips.rotation); step.Take(rig, b, transform.position, _grounded ? 1f - Mathf.Clamp01((_smoothVelocity.magnitude - 1f) / 1.5f) : 0f);
        }
        /// <summary>The knife goes from his ribs straight in, up to the guard; a rifle comes round with the butt first.</summary>
        void Strike(ref Vector3 pos, ref Quaternion rot, float size)
        {
            var b = _blow; var front = b.Front; var at = b.Skin(size);
            if (!TwoHands)
            {
                var ribs = rig[Bone.Spine2].position + front * new Vector3(0.25f, -0.25f, 0.02f) * size; var q = Quaternion.LookRotation(at - ribs) * Quaternion.Euler(0f, 0f, -20f); pos = Vector3.Lerp(pos, ribs, b.Low); rot = Quaternion.Slerp(rot, q, b.Low); pos = Vector3.Lerp(pos, at + q * (Vector3.forward * ((_blade ? 0.09f : 0.02f) + 0.05f * b.Press) - _tip), b.Reach); rot = Quaternion.Slerp(rot, q, b.Reach);
            }
            else
            {
                var q = front * Quaternion.Euler(-14f, -104f - 16f * b.Press, 0f); var butt = _hold.butt.z < 0f ? _hold.butt : new Vector3(0f, 0.02f, -0.1f); pos += front * new Vector3(0.05f, 0.04f, -0.12f) * (b.Wind * size); rot *= Quaternion.Euler(-10f * b.Wind, 16f * b.Wind, 0f);
                pos = Vector3.Lerp(pos, at + front * new Vector3(0.15f, 0.05f, 0.02f + 0.05f * b.Press) * size - q * butt, b.Reach); rot = Quaternion.Slerp(rot, q, b.Reach);
            }
        }

        /// <summary>The magazine is where the hand is, from the moment it leaves the gun until the new one is in. Only a pistol lets the empty one fall.</summary>
        void Carry(float reload)
        {
            _mag.Fall(transform.position.y); if (reload < 0f || _doing is not { Back: > 0f } || _workAt <= _doing.Leave || _workAt >= _doing.Back) { _mag.Seat(); return; }
            var u = Mathf.InverseLerp(_doing.Leave, _doing.Back, _workAt); if (!_mag.Out && _mag.Falls) _mag.Drop(_smoothVelocity); var hand = rig[Bone.L_Hand]; _doing.Held(hand.position, hand.rotation * LeftHandRef, _mag.Falls ? 1f : u, out var at, out var q); _mag.Hold(at, q, u > 0.52f || u < 0.47f && !_mag.Falls);
        }
        /// <summary>0 before, 1 after, smooth in between.</summary>
        static float Between(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
        float Pitch => Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(_aim.y, -1f, 1f)) * Mathf.Rad2Deg, -85f, 85f);

        /// <summary>
        /// Brings a hand to its place. No wrist bends further than a man's: first the elbow gives way, then the hand turns a little in its grip, about the palm.
        /// exact: the hand works at something and has to be right there.
        /// </summary>
        void Arm(Bone upper, Vector3 at, Quaternion turn, Vector3 pole, Vector3 hinge, Quaternion hand, bool exact)
        {
            const float Most = 40f, Give = 32f; var s = rig[upper]; var e = rig[upper + 1]; var h = rig[upper + 2]; var from = s.position; var size = rig.Root.localScale.x; var l1 = e.localPosition.magnitude * size; var l2 = h.localPosition.magnitude * size;
            if (!_climb.Busy)
            {
                var along = turn * Vector3.forward; pole = Limb.Ease(from, at, l1, l2, pole, along, exact ? Most : Most + 14f, _spine, _spineUp, 0.22f * size, out var arm);
                var over = exact ? 0f : Vector3.Angle(arm, along) - Most; if (over > 0f) { at += along * (Wrist * size); turn = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(along, arm), Mathf.Min(over, Give)) * turn; at -= turn * Vector3.forward * (Wrist * size); }
            }
            Limb.Arm(s, e, h, from, l1, l2, at, turn * Quaternion.Inverse(hand), pole, hinge, 0.55f);
        }

        Vector3 Elbow(Vector3 pole, float side)
        {
            var t = Time.time - _throwAt; if (_climb.Busy) return _climb.Elbow(pole, side); if (side > 0f || t is < 0f or >= Overarm.Seconds) return pole;
            return Vector3.Lerp(pole, Quaternion.Euler(0, Quaternion.LookRotation(_aim).eulerAngles.y, 0) * Vector3.Lerp(new Vector3(-0.55f, 0.05f, -0.25f), new Vector3(-0.42f, 0.22f, 0.3f), Mathf.SmoothStep(0, 1, (t - 0.39f) / 0.1f)), _toss.Arm);
        }

        /// <summary>What a hand does at the gun right now: pump or bolt after a shot, or one round after the other.</summary>
        void Work(float reload)
        {
            _doing = _right = null; var t = 0f;
            if (reload >= 0f && _swap != null)
            {
                // Shot empty: a longer clip, or the short one and then the bolt.
                _doing = _swap; t = reload; if (_empty && _swapEmpty != null) { _doing = _swapEmpty; if (_boltEmpty != null) { _right = _boltEmpty; _rightWork = _boltEmpty.At(t); } }
                else if (_empty && _cycle != null) { var first = _swap.Seconds / (_swap.Seconds + _cycle.Seconds); if (t < first) t /= first; else { _doing = _cycle; t = (t - first) / (1f - first); } }
            }
            else if (reload >= 0f && _feed != null)
            {
                var all = _def.shellLoopTime * _rounds; t = reload * (_def.shellStartTime + all + _def.shellEndTime) - _def.shellStartTime;
                if (t < 0f) { _doing = _feedIn; t = 1f + t / _def.shellStartTime; } else if (t < all) { _doing = _feed; t = t / _def.shellLoopTime % 1f; } else { _doing = _feedOut; t = (t - all) / _def.shellEndTime; }
            }
            else if (_cycle != null && reload < 0f) { t = Window(_cycleAt + _def.rechamberTime * 0.12f, _def.rechamberTime * 0.88f); if (t >= 0f) _doing = _cycle; }
            var busy = _doing != null; if (_round) { var show = busy && _visible && _doing == _feed && t is > 0.02f and < 0.47f; if (_round.gameObject.activeSelf != show) _round.gameObject.SetActive(show); }
            if (_doing is { Right: true }) { _right = _doing; _rightWork = _doing.At(t); } if (_right != null != _bolting) { _bolting = _right != null; if (_bolting) Curl(Bone.R_Index1, RightCurl, 46, 62, 38); else Curl(Bone.R_Index1, RightCurl, 18, 32, 22); }
            _workAt = t; if (busy) _work = _doing.At(t); if (_action && (busy || _busy)) { _action.localPosition = _actionAt + new Vector3(0f, 0f, busy ? _work.Back : 0f); _action.localRotation = Quaternion.Euler(0f, 0f, busy ? _work.Lift : 0f); } _busy = busy;
        }

        /// <summary>The middle of a palm, for the checks: hands turn about it when a wrist needs it.</summary>
        public Vector3 Palm(bool right) { var h = rig[right ? Bone.R_Hand : Bone.L_Hand]; return h.position + h.rotation * (right ? RightHandRef : LeftHandRef) * Vector3.forward * (Wrist * rig.Root.localScale.x); }
        public Vector3 Palm(Transform grip) => grip.position + grip.forward * (Wrist * rig.Root.localScale.x);
        const float Wrist = 0.075f; Vector3 _leftWant, _rightWant;
        /// <summary>How far the left and the right hand are from where they should be, in metres: an arm that does not reach. For the checks.</summary>
        public Vector2 Short => new(Vector3.Distance(_leftWant, Palm(false)), Vector3.Distance(_rightWant, Palm(true)));
        /// <summary>Where a butt belongs: the hollow between collarbone and arm, on top of the vest.</summary>
        public Vector3 Pocket => rig[Bone.R_UpperArm].position + rig[Bone.Spine2].rotation * new Vector3(-0.045f, -0.03f, 0.065f) * rig.Root.localScale.x;
        /// <summary>The middle of the butt plate of the gun in his hands, or null when it has no stock.</summary>
        public Vector3? Butt => _gun && _hold.butt.z < 0f ? _gun.transform.TransformPoint(_hold.butt) : null;

        /// <summary>The shoulder comes up and forward to the butt, as far as a collarbone goes: the stock rests in it and not beside the neck.</summary>
        void Shoulder(Vector3 butt, float most)
        {
            if (most <= 0f) return; var c = rig[Bone.R_Clavicle]; c.rotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Pocket - c.position, butt - c.position), most) * c.rotation;
        }

        /// <summary>Swings the collarbone a little toward far targets, so long reaches do not lock the elbow.</summary>
        void Shrug(Bone clavicle, Transform shoulder, Vector3 target, float size)
        {
            var c = rig[clavicle]; var far = Mathf.InverseLerp(0.30f, 0.58f, (target - shoulder.position).magnitude / size); if (far <= 0) return;
            var q = Quaternion.FromToRotation(shoulder.position - c.position, target - c.position); c.rotation = Quaternion.Slerp(Quaternion.identity, q, far * 0.22f) * c.rotation;
            // Still too far for a straight arm: the whole shoulder goes after it.
            var elbow = rig[clavicle + 2].position; var arm = (elbow - shoulder.position).magnitude + (rig[clavicle + 3].position - elbow).magnitude; var over = ((target - shoulder.position).magnitude - arm * 0.985f) / size; if (over <= 0f) return;
            q = Quaternion.FromToRotation(shoulder.position - c.position, target - c.position); c.rotation = Quaternion.Slerp(Quaternion.identity, q, Mathf.Min(over * 7f, 0.7f)) * c.rotation;
        }
    }
}
