using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Hardscope
{
    /// <summary>
    /// Plays a ClipSet on a skeleton without an animator controller. Loops are weighted by hand and share one clock, so feet stay in step while gaits blend.
    /// On top of them one action at a time plays on the whole body or on the upper half.
    /// </summary>
    public sealed class ClipPlayer
    {
        readonly ClipSet _set; readonly float[] _want, _have; float _sum; readonly AnimationClipPlayable[] _loops;
        PlayableGraph _graph; AnimationMixerPlayable _mix; AnimationLayerMixerPlayable _layers;
        readonly AnimationMixerPlayable[] _slot = new AnimationMixerPlayable[2]; readonly AnimationClipPlayable[] _act = new AnimationClipPlayable[2];
        readonly float[] _actWeight = new float[2], _actFadeOut = new float[2]; readonly float[] _actFadeIn = new float[2]; readonly bool[] _hold = new bool[2]; readonly int[] _actClip = new int[2];

        public ClipPlayer(Animator animator, ClipSet set)
        {
            _set = set; var n = set.entries.Length; _want = new float[n]; _have = new float[n]; _loops = new AnimationClipPlayable[n];
            _graph = PlayableGraph.Create(animator.name); _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            _mix = AnimationMixerPlayable.Create(_graph, n);
            for (var i = 0; i < n; i++)
            {
                if (!set.entries[i].clip.isLooping) continue;
                _loops[i] = AnimationClipPlayable.Create(_graph, set.entries[i].clip); _loops[i].SetSpeed(0); _loops[i].SetApplyFootIK(false); _graph.Connect(_loops[i], 0, _mix, i);
            }
            _layers = AnimationLayerMixerPlayable.Create(_graph, 3); _graph.Connect(_mix, 0, _layers, 0); _layers.SetInputWeight(0, 1f);
            for (var s = 0; s < 2; s++) { _slot[s] = AnimationMixerPlayable.Create(_graph, 1); _graph.Connect(_slot[s], 0, _layers, s + 1); }
            if (set.upperBody) _layers.SetLayerMaskFromAvatarMask(2, set.upperBody);
            AnimationPlayableOutput.Create(_graph, "Body", animator).SetSourcePlayable(_layers); _graph.Play();
        }

        public ClipSet Set => _set;
        public void ClearWeights() { for (var i = 0; i < _want.Length; i++) _want[i] = 0f; }
        public void Add(int clip, float weight) => _want[clip] += weight;
        /// <summary>Weights as they are on screen now.</summary>
        public float Weight(int clip) => _have[clip];
        /// <summary>The same as a part of the whole pose.</summary>
        public float Share(int clip) => _sum > 0f ? _have[clip] / _sum : 0f;

        /// <summary>Moves on-screen weights toward the wanted ones and sets every loop to this point of its cycle (0..1).</summary>
        public void Apply(float phase, float idlePhase, float halfLife, float dt) { Blend(halfLife, dt); Show(phase, idlePhase, dt); }

        /// <summary>First half of Apply: only the weights. What they add up to may decide how fast the cycle turns.</summary>
        public void Blend(float halfLife, float dt)
        {
            _sum = 0f; var k = halfLife <= 0 ? 0f : Mathf.Pow(2f, -dt / halfLife); for (var i = 0; i < _want.Length; i++) { _have[i] = Mathf.Lerp(_want[i], _have[i], k); if (_have[i] < 0.002f) _have[i] = 0f; _sum += _have[i]; }
        }

        /// <summary>Second half: puts every loop at its place.</summary>
        public void Show(float phase, float idlePhase, float dt)
        {
            for (var i = 0; i < _have.Length; i++)
            {
                if (!_loops[i].IsValid()) continue;
                _mix.SetInputWeight(i, Share(i)); if (_have[i] <= 0f) continue;
                var e = _set.entries[i]; _loops[i].SetTime((e.velocity == Vector2.zero ? idlePhase : phase) * e.clip.length);
            }
            for (var s = 0; s < 2; s++) StepAction(s, dt);
        }

        void StepAction(int s, float dt)
        {
            if (!_act[s].IsValid()) return;
            var left = (_act[s].GetAnimationClip().length - (float)_act[s].GetTime()) / Mathf.Max(0.01f, (float)_act[s].GetSpeed());
            var ending = !_hold[s] && left < _actFadeOut[s]; _actWeight[s] = Mathf.MoveTowards(_actWeight[s], ending ? 0f : 1f, dt / Mathf.Max(0.01f, ending ? _actFadeOut[s] : _actFadeIn[s]));
            _layers.SetInputWeight(s + 1, Mathf.SmoothStep(0, 1, _actWeight[s])); if (ending && _actWeight[s] <= 0f) Stop(s);
        }

        /// <summary>Starts an action and returns its length in seconds. upper = keep the legs walking. hold = stay in the last frame until something else comes.</summary>
        public float Play(int clip, bool upper, float speed = 1f, float fadeOut = 0.18f, bool hold = false, bool instant = false, float fadeIn = 0.09f)
        {
            var s = upper ? 1 : 0; var from = _act[s].IsValid() ? _actWeight[s] * (_hold[s] ? 1f : 0.5f) : 0f; Stop(s); if (!upper) Stop(1);
            var c = _set.entries[clip].clip; _act[s] = AnimationClipPlayable.Create(_graph, c); _act[s].SetApplyFootIK(false); _act[s].SetSpeed(speed); _graph.Connect(_act[s], 0, _slot[s], 0); _slot[s].SetInputWeight(0, 1f);
            _actWeight[s] = instant ? 1f : from; _actFadeOut[s] = fadeOut; _actFadeIn[s] = fadeIn; _hold[s] = hold; _actClip[s] = clip; _layers.SetInputWeight(s + 1, _actWeight[s]); return c.length / speed;
        }
        public bool Busy(bool upper) => _act[upper ? 1 : 0].IsValid();
        /// <summary>How much of the pose is the action on the whole body, 0..1.</summary>
        public float Covered => _act[0].IsValid() ? Mathf.SmoothStep(0, 1, _actWeight[0]) : 0f;
        /// <summary>The action on the whole body and how far through it is (0..1), or -1.</summary>
        public int Acting(out float share) { share = 0f; if (!_act[0].IsValid()) return -1; share = Mathf.Clamp01((float)_act[0].GetTime() / _act[0].GetAnimationClip().length); return _actClip[0]; }
        /// <summary>Ends an action that is held (or runs round and round) softly.</summary>
        public void Release(bool upper, float fade) { var s = upper ? 1 : 0; if (!_act[s].IsValid()) return; _hold[s] = false; _actFadeOut[s] = fade; if (_act[s].GetAnimationClip().isLooping) _act[s].SetTime(_act[s].GetTime() + 1000.0 * _act[s].GetAnimationClip().length); }
        /// <summary>From here on the action runs at this speed.</summary>
        public void Pace(bool upper, float speed) { var s = upper ? 1 : 0; if (_act[s].IsValid()) _act[s].SetSpeed(speed); }
        /// <summary>Lets the action on the whole body run back to its first frame and stay there.</summary>
        public void Rewind(float speed) { if (!_act[0].IsValid()) return; _hold[0] = true; _act[0].SetSpeed(-speed); }
        public void StopAll() { Stop(0); Stop(1); }
        void Stop(int s) { if (!_act[s].IsValid()) return; _layers.SetInputWeight(s + 1, 0f); _slot[s].DisconnectInput(0); _act[s].Destroy(); _act[s] = default; _actWeight[s] = 0f; }

        /// <summary>Evaluates now instead of waiting for the frame's animation step (editor pictures, respawns).</summary>
        public void Evaluate() => _graph.Evaluate(0f);
        public void Dispose() { if (_graph.IsValid()) _graph.Destroy(); }
    }
}
