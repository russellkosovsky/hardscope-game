using System;
using System.IO;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>What Tools/weapons/build.py writes beside each model: sockets, clip ranges, sound moments. Unity axes, metres, in the gun's own space.</summary>
    [Serializable]
    public class RigData
    {
        [Serializable] public class Clip { public string name; public int first, last; public VmMoment[] moments; }
        [Serializable] public class Cam { public Vec position; public float pitch, yaw; }
        [Serializable] public class Sight { public Vec position, forward; public string bone; }
        [Serializable] public class Lens { public string kind; public float radius; public Vec position; }
        [Serializable] public class Hand { public Vec position, forward, up; public Quaternion Rotation => Quaternion.LookRotation(forward.V, up.V); }
        /// <summary>Sockets of the world model, relative to the right hand grip. action = the axis of pump or bolt.</summary>
        [Serializable] public class Placed { public Vec muzzle, eject, action; public Hand leftHand, rightHand; }
        [Serializable] public class Probe { public string clip, bone; public float time; public Vec position; }
        [Serializable] public class Vec { public float x, y, z; public Vector3 V => new(x, y, z); }

        public string id, root, bolt; public Lens lens; public Clip[] clips; public Cam cam; public Sight sight; public Vec muzzle, eject, grip; public Placed world; public Probe[] check;

        public static RigData Load(string id) => JsonUtility.FromJson<RigData>(File.ReadAllText($"Tools/weapons/rigs/{id}.json"));
    }
}
