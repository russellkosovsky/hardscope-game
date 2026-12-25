using UnityEngine;

namespace Hardscope
{
    /// <summary>The round between a soldier's fingers while he loads one after the other. One small mesh for each gun that is loaded that way.</summary>
    static class Cartridge
    {
        static Mesh _mesh; static Material _shell, _bullet, _grenade;

        /// <summary>moment = when the hand pushes it in: it then lies along the gun. hand = turns the wrist's frame into the bone's.</summary>
        public static Transform Make(Transform hand, WorldWeapon gun, WeaponDef def, in GunTake.Moment moment, Quaternion wrist)
        {
            if (!_mesh) Build(gun.renderers[0].sharedMaterial); var shot = def.weaponClass == WeaponClass.Shotgun; var big = def.weaponClass == WeaponClass.Launcher; var t = new GameObject("Round").transform; t.SetParent(hand, false); t.gameObject.layer = hand.gameObject.layer;
            t.localPosition = wrist * (big ? new Vector3(0.02f, -0.055f, 0.10f) : shot ? new Vector3(0.028f, -0.046f, 0.102f) : new Vector3(0.016f, -0.041f, 0.113f)); t.localRotation = wrist * Quaternion.Inverse(moment.Turn); t.localScale = big ? new Vector3(0.040f, 0.040f, 0.095f) : shot ? new Vector3(0.0203f, 0.0203f, 0.068f) : new Vector3(0.0112f, 0.0112f, 0.040f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = big ? _grenade : shot ? _shell : _bullet; t.gameObject.SetActive(false); return t;
        }

        /// <summary>A cylinder of length and width 1 along z, its base at the back in brass. The gun's own material lends the shader, so nothing new has to be in the build.</summary>
        static void Build(Material gun)
        {
            const int n = 10; var v = new Vector3[n * 6]; var nor = new Vector3[n * 6]; var uv = new Vector2[n * 6]; var tri = new int[n * 12 + (n - 2) * 6]; var at = 0;
            void Ring(int start, float z, float width, float u, Vector3 flat) { for (var i = 0; i < n; i++) { var a = i * Mathf.PI * 2f / n; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); v[start + i] = o * (width * 0.5f) + Vector3.forward * z; nor[start + i] = flat == default ? o : flat; uv[start + i] = new Vector2(u, 0.5f); } }
            Ring(0, -0.5f, 1.1f, 0.25f, default); Ring(n, -0.28f, 1f, 0.25f, default); Ring(n * 2, -0.28f, 1f, 0.75f, default); Ring(n * 3, 0.5f, 0.94f, 0.75f, default); Ring(n * 4, -0.5f, 1.1f, 0.25f, Vector3.back); Ring(n * 5, 0.5f, 0.94f, 0.75f, Vector3.forward);
            for (var side = 0; side < 2; side++) for (var i = 0; i < n; i++) { var a = side * n * 2 + i; var b = side * n * 2 + (i + 1) % n; tri[at++] = a; tri[at++] = b; tri[at++] = a + n; tri[at++] = b; tri[at++] = b + n; tri[at++] = a + n; }
            for (var i = 1; i < n - 1; i++) { tri[at++] = n * 4; tri[at++] = n * 4 + i + 1; tri[at++] = n * 4 + i; tri[at++] = n * 5; tri[at++] = n * 5 + i; tri[at++] = n * 5 + i + 1; }
            _mesh = new Mesh { name = "Round", vertices = v, normals = nor, uv = uv, triangles = tri }; _mesh.RecalculateTangents(); _mesh.RecalculateBounds(); _mesh.UploadMeshData(true); _shell = Paint(gun, new Color(0.45f, 0.03f, 0.03f), 0.35f); _bullet = Paint(gun, new Color(0.55f, 0.27f, 0.12f), 0.6f); _grenade = Paint(gun, new Color(0.13f, 0.15f, 0.07f), 0.4f);
        }
        static Material Paint(Material gun, Color front, float gloss)
        {
            var brass = new Color(0.72f, 0.52f, 0.22f); var c = new Texture2D(2, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; c.SetPixels(new[] { brass, front }); c.Apply(false, true); var m = new Texture2D(2, 1, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point }; m.SetPixels(new[] { new Color(0.9f, 1, 0, 0.6f), new Color(gloss > 0.5f ? 0.9f : 0f, 1, 0, gloss) }); m.Apply(false, true);
            var p = new Material(gun) { name = "Round" }; p.SetTexture("_BaseMap", c); p.SetTexture("_MetallicGlossMap", m); p.SetTexture("_OcclusionMap", m); p.SetTexture("_BumpMap", null); p.SetTexture("_DetailNormalMap", null); p.SetColor("_BaseColor", Color.white); return p;
        }
    }
}
