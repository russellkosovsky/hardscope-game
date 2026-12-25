using UnityEngine;

namespace Hardscope
{
    /// <summary>For one night the dead remember how it was: back straight, one hand out for a hand that is not there, the other around nobody's back, swaying in three-four time. Whoever orders it turns and carries the body; the feet step round by themselves.</summary>
    public partial class UndeadBody
    {
        const float Bar = 1.8f;      // seconds of one bar
        // Metres of a man of normal size, from the ground under him.
        static readonly Vector3 HandOut = new(-0.52f, 1.40f, 0.26f), HandRound = new(0.13f, 1.20f, 0.40f);
        float _waltz, _waltzUntil = -1f, _waltzFrom; StepRound _dance; bool _dancing;

        public override bool PlayAct(string act, float seconds)
        {
            if (act != "waltz" || _dead || LegsBusy || Heavy) return false; Setup(); _player.StopAll(); _dancing = true; _waltzUntil = seconds > 0f ? Time.time + seconds : float.MaxValue; _waltzFrom = Time.time - _idlePhase * Bar; return true;
        }
        void Waltz(float dt)
        {
            if (_dancing && (Time.time > _waltzUntil || LegsBusy || _player.Busy(false))) _dancing = false; if (!_dancing && _waltz <= 0f) return; _waltz = Mathf.MoveTowards(_waltz, _dancing ? 1f : 0f, dt / 0.7f); var w = Mathf.SmoothStep(0f, 1f, _waltz); var beat = (Time.time - _waltzFrom) / Bar * Mathf.PI * 2f; var root = rig.Root; var size = root.lossyScale.y;
            // Up on the second and third beat, a lean into every bar, and whatever way the clip bends the back, it is straight now.
            var hips = rig.bones[0]; hips.position += Vector3.up * ((0.012f + 0.018f * Mathf.Sin(beat - 0.6f)) * size * w); var lean = Quaternion.AngleAxis(4.5f * Mathf.Sin(beat * 0.5f), root.forward); rig[Bone.Spine1].rotation = Quaternion.Slerp(rig[Bone.Spine1].rotation, lean * root.rotation, 0.75f * w); rig[Bone.Spine2].rotation = Quaternion.Slerp(rig[Bone.Spine2].rotation, lean * root.rotation * Quaternion.Euler(-6f, 0f, 0f), 0.85f * w);
            rig[Bone.Neck].rotation = Quaternion.Slerp(rig[Bone.Neck].rotation, root.rotation * Quaternion.Euler(0f, -14f, 0f), 0.8f * w); rig[Bone.Head].rotation = Quaternion.Slerp(rig[Bone.Head].rotation, lean * root.rotation * Quaternion.Euler(-6f, -24f, 7f), 0.85f * w);
            _dance ??= new StepRound(); if (_waltz > 0f) _dance.Apply(rig, transform, _dancing && _speed < 0.15f, dt);
            var bob = Vector3.up * (0.02f * Mathf.Sin(beat - 0.9f)); if ((_gone & 1 << 2) == 0) Poser.Hand(rig, true, root.TransformPoint(HandOut + bob), root.TransformDirection(new Vector3(-0.55f, 0.45f, 0.7f)), root.TransformDirection(new Vector3(-0.3f, 0.6f, -0.7f)), w);
            if ((_gone & 1 << 3) == 0) Poser.Hand(rig, false, root.TransformPoint(HandRound + bob), root.TransformDirection(new Vector3(-0.95f, 0.1f, 0.25f)), root.TransformDirection(new Vector3(0.25f, 0.1f, 0.95f)), w); if (_waltz <= 0f) _dance.Reset();
        }
        void EndWaltz() { _dancing = false; _waltz = 0f; _dance?.Reset(); }
    }
}
