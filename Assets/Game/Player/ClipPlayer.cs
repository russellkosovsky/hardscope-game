using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Hardscope
{
    /// <summary>Plays a weapon's clips with crossfades. Evaluated by hand inside the player's own update, so a shot moves the gun on the frame it is fired. No allocation after construction.</summary>
    public sealed class ClipPlayer
    {
        struct Track { public AnimationClipPlayable Clip; public VmAction Action; public float Length, Weight, FadeIn, FadeOut, Speed; public bool On, Loop; public VmMoment[] Moments; public int Next; }

        PlayableGraph _graph; AnimationMixerPlayable _mixer; readonly Track[] _tracks; int _current = -1, _idle = -1, _idleEmpty = -1;
        public bool Empty;
        /// <summary>A named moment of the playing clip went by: "magin", "bolt"...</summary>
        public event Action<VmAction, string> Moment;

        public ClipPlayer(ViewmodelRig rig)
        {
            _graph = PlayableGraph.Create(rig.name); _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var n = 0; foreach (var c in rig.clips) if (c.clip) n += c.action is VmAction.Fire or VmAction.FireLast ? 2 : 1;
            _tracks = new Track[n]; _mixer = AnimationMixerPlayable.Create(_graph, n); var k = 0;
            foreach (var c in rig.clips)
            {
                if (!c.clip) continue;
                // Two of each fire clip, so a new shot can fade over the last one.
                for (var copy = 0; copy < (c.action is VmAction.Fire or VmAction.FireLast ? 2 : 1); copy++, k++)
                {
                    var p = AnimationClipPlayable.Create(_graph, c.clip); p.SetApplyFootIK(false); p.SetSpeed(0); _graph.Connect(p, 0, _mixer, k);
                    _tracks[k] = new Track { Clip = p, Action = c.action, Length = c.clip.length, Loop = c.action is VmAction.Idle or VmAction.IdleEmpty || c.clip.isLooping && c.action != VmAction.ReloadLoop, Moments = c.moments };
                    if (c.action == VmAction.Idle) _idle = k; if (c.action == VmAction.IdleEmpty) _idleEmpty = k;
                }
            }
            AnimationPlayableOutput.Create(_graph, "gun", rig.animator).SetSourcePlayable(_mixer); _graph.Play();
            Idle(0f); Evaluate(0f);
        }

        public void Dispose() { if (_graph.IsValid()) _graph.Destroy(); }

        public bool Has(VmAction a) { foreach (var t in _tracks) if (t.Action == a) return true; return false; }
        public float Length(VmAction a) { foreach (var t in _tracks) if (t.Action == a) return t.Length; return 0f; }
        public bool HasMoments(VmAction a) { foreach (var t in _tracks) if (t.Action == a) return t.Moments is { Length: > 0 }; return false; }
        public VmAction Current => _current >= 0 ? _tracks[_current].Action : VmAction.Idle;

        public void Idle(float fade = 0.12f) { var i = Empty && _idleEmpty >= 0 ? _idleEmpty : _idle; if (i >= 0 && i != _current) Start(i, 1f, fade); }

        /// <summary>Plays a clip once, stretched to last this many seconds (0 = natural speed), then returns to idle. False if the weapon has no such clip.</summary>
        public bool Play(VmAction a, float seconds = 0f, float fade = 0.06f, float from = 0f)
        {
            var pick = -1; for (var k = 0; k < _tracks.Length; k++) if (_tracks[k].Action == a && (pick < 0 || !_tracks[k].On)) pick = k;
            if (pick < 0) return false;
            Start(pick, seconds > 0f ? _tracks[pick].Length / seconds : 1f, fade, from); return true;
        }

        /// <summary>These wait at their end, because PlayerWeapons starts what follows. Heading home in between made the hands snap back from shell to shell, a gun that was put away came up once more, the arm sank before it threw. One more round of the loop would put a seated shell back into the hand.</summary>
        static bool Waits(VmAction a) => a is VmAction.ReloadStart or VmAction.ReloadLoop or VmAction.Holster or VmAction.ThrowStart or VmAction.ThrowEnd;

        void Start(int k, float speed, float fade, float from = 0f)
        {
            for (var j = 0; j < _tracks.Length; j++) if (j != k && _tracks[j].On) { _tracks[j].On = false; _tracks[j].FadeOut = fade; }
            ref var t = ref _tracks[k]; t.On = true; t.FadeIn = fade; t.Speed = speed; t.Next = 0; _current = k; if (fade <= 0f) t.Weight = 1f;
            t.Clip.SetTime(from); t.Clip.SetTime(from);   // twice, so the jump is not read as movement
        }

        public void Evaluate(float dt)
        {
            for (var k = 0; k < _tracks.Length; k++)
            {
                ref var t = ref _tracks[k];
                t.Weight = t.On ? t.FadeIn <= 0f ? 1f : Mathf.Min(1f, t.Weight + dt / t.FadeIn) : t.FadeOut <= 0f ? 0f : Mathf.Max(0f, t.Weight - dt / t.FadeOut);
                if (t.Weight <= 0f && !t.On) continue;
                var time = (float)t.Clip.GetTime() + dt * t.Speed; if (t.Loop) time = Mathf.Repeat(time, Mathf.Max(0.01f, t.Length));
                t.Clip.SetTime(Mathf.Min(time, t.Length - 0.001f));   // not the very end: there a clip that repeats is back at its beginning
                if (k != _current) continue;
                while (t.Moments != null && t.Next < t.Moments.Length && time >= t.Moments[t.Next].time) { var name = t.Moments[t.Next++].name; Moment?.Invoke(t.Action, name); }   // in two steps: with nobody listening the call and its ++ would be skipped, for ever
                if (!t.Loop && !Waits(t.Action) && time >= t.Length - 0.1f * t.Speed) Idle();
            }
            var sum = 0f; foreach (var t in _tracks) sum += t.Weight;
            for (var k = 0; k < _tracks.Length; k++) _mixer.SetInputWeight(k, sum > 0f ? _tracks[k].Weight / sum : 0f);
            _graph.Evaluate(0f);
        }
    }
}
