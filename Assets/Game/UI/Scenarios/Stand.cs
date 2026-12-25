using UnityEngine;

namespace Hardscope
{
    /// <summary>Where the pretend matches take place: on the test range. A finished game comes without test scenes, there it is Outpost's first spawn. Places count in the range's metres either way.</summary>
    public static class Stand
    {
        static bool Range => Play.CanLoad("Dev_Range"); static Transform Spawn => MapMarker.Find(MarkerType.SpawnAlpha)[0].transform;
        public static string Scene => Range ? "Dev_Range" : "MP_Outpost";
        public static Vector3 At(float x, float y, float z) => Range ? new Vector3(x, y, z) : Spawn.TransformPoint(x, y, z + 8);
        public static Quaternion Look(float yaw, float pitch) => Quaternion.Euler(pitch, Range ? yaw : Spawn.eulerAngles.y + yaw, 0);
        public static Camera Cam() { var look = Look(0, 3).eulerAngles; return HudGallery.Cam(At(0, 1.7f, -8), look.y, look.x); }
    }
}
