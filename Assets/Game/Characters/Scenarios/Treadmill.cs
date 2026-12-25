using UnityEngine;

namespace Hardscope
{
    /// <summary>Lets a body walk without leaving its place: carries it forward and puts it back every metre.</summary>
    [DefaultExecutionOrder(-50)]
    public class Treadmill : MonoBehaviour
    {
        DummyActor _a; Vector3 _home;
        void Start() { _a = GetComponent<DummyActor>(); _home = transform.position; _a.Move = new Vector3(0, 0, _a.Soldier ? 2.8f : _a.Undead.GaitSpeed(UndeadGait.Walk)); }
        void Update() { if ((transform.position - _home).sqrMagnitude > 0.6f) _a.Move.z = -_a.Move.z; }
    }
}
