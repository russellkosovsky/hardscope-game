using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>A worked example of MapKit: a yard with a small two-room building, stairs, pipes, props. Copy the pattern for real maps.</summary>
    public static class MapKitSample
    {
        [MenuItem("Hardscope/Dev/Build MapKit Sample")]
        public static void Build()
        {
            var k = new MapKit("Dev/Sample", "Dev_Sample"); k.Info.displayName = "Sample"; k.Info.playArea = new Bounds(new Vector3(0, 4, 0), new Vector3(34, 12, 34)); k.Info.minimapRect = new Rect(-17, -17, 34, 34);
            var conc = k.Surface("ConcreteWorn"); var brick = k.Surface("BrickRed"); var plaster = k.Surface("PlasterPainted"); var iron = k.Surface("CorrugatedIron");
            k.Sun(32, -40, new Color(1f, 0.9f, 0.76f), 3.4f); RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Rendering/Dev/M_Sky.mat"); k.Look("Look_Drydock");
            k.Group("Ground"); k.Slab("Yard", new Vector3(-16, 0, -16), new Vector3(16, 0, 16), 0.4f, conc);
            k.Group("Building"); Vector3 a = new(-9, 0, 2), b = new(3, 0, 2), c = new(3, 0, 11), d = new(-9, 0, 11);
            k.Wall("South", b, a, 3.6f, 0.3f, brick, plaster, Opening.Door(4.5f, 1.6f, 2.3f), Opening.Window(8f)); k.Wall("West", a, d, 3.6f, 0.3f, brick, plaster, Opening.Window(3.5f, 2f)); k.Wall("North", d, c, 3.6f, 0.3f, brick, plaster); k.Wall("East", c, b, 3.6f, 0.3f, brick, plaster, Opening.Door(3f));
            k.Wall("Divider", new Vector3(-3, 0, 11), new Vector3(-3, 0, 2), 3.6f, 0.16f, plaster, plaster, Opening.Door(3.5f, 1.4f)); k.Slab("Roof", new Vector3(-9.4f, 3.8f, 1.6f), new Vector3(3.4f, 3.8f, 11.4f), 0.2f, conc, plaster, new Rect(1f, 8.2f, 1.8f, 2.6f));
            k.Stairs("ToRoof", new Vector3(5.2f, 0, 3), 0, 1.4f, 3.8f, 5.5f, conc); k.Box("Landing", new Vector3(4.6f, 3.7f, 9.2f), new Vector3(2.6f, 0.2f, 1.5f), conc); k.Pipe("Drain", 0.06f, iron, false, new Vector3(-9.3f, 3.6f, 1.75f), new Vector3(-9.3f, 0.2f, 1.75f), new Vector3(-9.6f, 0.05f, 1.6f));
            k.Group("Props"); k.Prop("Container20_Rust", new Vector3(-8, 0, -8), 90); k.Prop("Container20_Rust", new Vector3(8, 0, -6), 12); for (var i = 0; i < 5; i++) k.Prop("Barrel", new Vector3(1 + i * 0.7f, 0, 1.2f - i % 2 * 0.5f), i * 50);
            k.Boxes("Planks", new[] { (new Vector3(-1, 0.05f, -3), new Vector3(2.4f, 0.05f, 0.2f), Quaternion.Euler(0, 20, 0)), (new Vector3(-0.8f, 0.1f, -2.8f), new Vector3(2.4f, 0.05f, 0.2f), Quaternion.Euler(0, 75, 0)) }, plaster);
            k.Group("Light"); k.Lamp("Bulb", new Vector3(-6, 3.2f, 6.5f), new Color(1f, 0.7f, 0.4f), 8, 8); k.Reflection(new Vector3(-6, 1.8f, 6.5f), new Vector3(6, 3.6f, 9)); k.Reflection(new Vector3(0, 2, -4), new Vector3(34, 8, 24)); k.Indoor(new Vector3(-3, 1.8f, 6.5f), new Vector3(12, 3.6f, 9));
            k.Group("Gameplay"); k.Marker(MarkerType.SpawnAlpha, new Vector3(-12, 0, -12), 45); k.Marker(MarkerType.SpawnBravo, new Vector3(12, 0, 12), 225);
            k.Finish("draft");
        }
    }
}
