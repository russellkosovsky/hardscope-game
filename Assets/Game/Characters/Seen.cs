using UnityEngine;

namespace Hardscope
{
    /// <summary>How near a body looks to the player. Feet that are out of the picture, or small in it, need no care: worked out once a frame for everybody.</summary>
    public static class Seen
    {
        /// <summary>Closer than this every foot is held and placed; up to Far only stairs and steps are; beyond, the clip walks by itself.</summary>
        public const float Close = 20f, Far = 40f, Never = 1e9f;
        /// <summary>For checks that look at everybody at once.</summary>
        public static bool All;
        static int _frame = -1; static bool _known; static Vector3 _eye, _ahead; static float _scale, _cone;

        /// <summary>Metres from the eye to a body that stands here, a scope counted in. Never: behind the camera or beside the picture.</summary>
        public static float From(Vector3 feet)
        {
            if (All) return 0f; if (Time.frameCount != _frame) Look(); if (!_known) return 0f;
            var x = feet.x - _eye.x; var y = feet.y + 0.9f - _eye.y; var z = feet.z - _eye.z; var far = Mathf.Sqrt(x * x + y * y + z * z); return x * _ahead.x + y * _ahead.y + z * _ahead.z < far * _cone - 1.2f ? Never : far * _scale;
        }
        static void Look()
        {
            _frame = Time.frameCount; var v = Local.View; _known = v; if (!_known) return; v.transform.GetPositionAndRotation(out _eye, out var turn); _ahead = turn * Vector3.forward; var up = Mathf.Tan(v.fieldOfView * 0.5f * Mathf.Deg2Rad);
            // Out to the corner of the picture and 10 degrees more, for a quick turn of the head.
            _scale = Mathf.Min(1f, up / 0.6f); _cone = Mathf.Cos(Mathf.Atan(up * Mathf.Sqrt(1f + v.aspect * v.aspect)) + 0.18f);
        }
    }
}
