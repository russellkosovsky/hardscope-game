using System.Collections;
using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// 5. The silver key opens the front of the desk in the Oval Office. In it stands a small model of the house with three slots as narrow as a feather, and a door in its cellar that is on no plan. In the light of the lantern foot prints of ash lead from the desk through the house to a wall in the vault.
    /// When the three feathers are in, that wall sinks into the ground.
    /// </summary>
    public sealed class DeskPart : SecretPart
    {
        public override SecretStep Step => SecretStep.Desk;
        QuestMark _desk, _wall; Transform _body, _front, _house; readonly Transform[] _slots = new Transform[3]; Quaternion _frontHome; Light _lock, _inside; public bool Opened { get; private set; } public int In { get; private set; } public QuestTracks Tracks { get; private set; } public QuestDoor Wall { get; private set; } public QuestSpot Spot { get; private set; } TextMeshPro _ash; Color _ashColour; public QuestMark At => _desk;

        public override void Build()
        {
            _desk = S.Mark("desk", null, 6f); _body = S.Put(_desk, "desk"); var m = QuestArt.Model("Desk", _body); _front = QuestArt.Part(m, "Front"); _house = QuestArt.Part(m, "House"); for (var i = 0; i < 3; i++) _slots[i] = QuestArt.Part(m, "Slot" + (i + 1)); var size = new Vector3(1.8f, 0.78f, 0.9f);
            if (!_front)
            {
                QuestArt.Block(_body, "Top", PrimitiveType.Cube, new Vector3(0, 0.76f, 0.45f), new Vector3(1.85f, 0.05f, 0.95f), QuestArt.Wood); foreach (var x in new[] { -0.65f, 0.65f }) QuestArt.Block(_body, "Side", PrimitiveType.Cube, new Vector3(x, 0.37f, 0.45f), new Vector3(0.5f, 0.74f, 0.85f), QuestArt.Wood); QuestArt.Block(_body, "Back", PrimitiveType.Cube, new Vector3(0, 0.37f, 0.08f), new Vector3(0.82f, 0.74f, 0.05f), new Color(0.05f, 0.03f, 0.02f));
                _front = QuestArt.Pivot(_body, "Front", new Vector3(0, 0.04f, 0.88f)); QuestArt.Block(_front, "Panel", PrimitiveType.Cube, new Vector3(0, 0.34f, 0), new Vector3(0.8f, 0.68f, 0.04f), QuestArt.Wood * 1.5f); QuestArt.Block(_front, "Lock", PrimitiveType.Cylinder, new Vector3(0, 0.56f, 0.022f), new Vector3(0.07f, 0.006f, 0.07f), new Color(0.75f, 0.78f, 0.82f), new Vector3(90, 0, 0));
                _house = QuestArt.Pivot(_body, "House", new Vector3(0, 0.2f, 0.5f)); QuestArt.Block(_house, "Middle", PrimitiveType.Cube, new Vector3(0, 0.08f, 0), new Vector3(0.3f, 0.16f, 0.14f), QuestArt.Paper); foreach (var x in new[] { -0.26f, 0.26f }) QuestArt.Block(_house, "Wing", PrimitiveType.Cube, new Vector3(x, 0.045f, 0), new Vector3(0.18f, 0.09f, 0.1f), QuestArt.Paper); QuestArt.Block(_house, "Cellar", PrimitiveType.Cube, new Vector3(0, -0.07f, 0), new Vector3(0.7f, 0.1f, 0.18f), new Color(0.24f, 0.12f, 0.08f)); QuestArt.Block(_house, "Door", PrimitiveType.Cube, new Vector3(0, -0.075f, 0.092f), new Vector3(0.05f, 0.07f, 0.004f), new Color(0.9f, 0.4f, 0.1f));
            }
            for (var i = 0; i < 3; i++) if (!_slots[i]) { _slots[i] = QuestArt.Pivot(_house ? _house : _body, "Slot" + (i + 1), new Vector3(0.16f - 0.16f * i, 0.19f, 0.03f)); QuestArt.Block(_slots[i], "Slit", PrimitiveType.Cube, Vector3.zero, new Vector3(0.06f, 0.012f, 0.014f), QuestArt.Ink); }
            _frontHome = _front.localRotation; if (_house) _house.gameObject.SetActive(false); QuestArt.Solid(_body, new Vector3(0, size.y / 2f, 0.45f), size); var at = _body.InverseTransformPoint(_front.position); _lock = QuestArt.Lamp(_body, new Vector3(at.x, 0.55f, at.z + 0.3f), new Color(0.75f, 0.86f, 1f), 0f, 1.6f); _lock.enabled = false; _inside = QuestArt.Lamp(_body, new Vector3(at.x, 0.5f, at.z - 0.05f), QuestArt.Ember, 0f, 2.4f); _inside.enabled = false;
            Spot = QuestSpot.On(_body, "Front", new Vector3(at.x, 0.55f, at.z + 0.1f), new Vector3(0.95f, 0.9f, 0.9f), () => !Opened ? S.Key ? "Turn the key" : "Locked" : In < 3 && S.Feathers > 0 ? "Lay a feather in" : null, Use);

            Wall = S.Wall; _wall = Wall.At; _ashColour = new Color(1f, 0.55f, 0.24f, 0f); _ash = QuestArt.Words(S.Mode.WorldRoot, "they walled us in", Vector3.zero, 0.3f, 3f, _ashColour); _ash.transform.SetPositionAndRotation(_wall.Point(0, 1.55f, (_wall.Real ? Mathf.Max(0.3f, _wall.Size.z) : 0.3f) / 2f + 0.03f), _wall.Turn * Quaternion.Euler(0, 180f, 3f));
        }

        public override void Begin() { _lock.enabled = true; }

        void Use()
        {
            var at = _desk.Point(0, 0.6f, 0.9f); if (!Opened) { if (!S.Key) { Services.Audio.Play2D(Cues.UiDeny); return; } Open(); S.Right(at); return; }
            Lay();
        }
        void Open() { Opened = true; S.State.Progress(); _lock.enabled = false; Play("desk_open", _desk.Point(0, 0.5f, 0.9f)); S.Say("A HOUSE IN THE DESK", "Three slots in its roof, as narrow as a feather", 0.8f); if (_house) _house.gameObject.SetActive(true); _inside.enabled = true; _inside.intensity = 1.3f; S.StartCoroutine(Fall()); Tracks = QuestTracks.Lay(Mode.WorldRoot, _desk.Point(0, 0, 1.3f), _wall.Point(0, 0, 0.9f)); }
        IEnumerator Fall() { for (var t = 0f; t < 1f; t += Time.deltaTime / 0.7f) { _front.localRotation = _frontHome * Quaternion.Euler(88f * t * t, 0, 0); yield return null; } _front.localRotation = _frontHome * Quaternion.Euler(88f, 0, 0); }
        void Lay()
        {
            var slot = _slots[In]; if (S.Feathers > 0) S.Feathers--; In++; var f = QuestArt.Pivot(slot, "Laid", new Vector3(0, 0.06f, 0)); f.localScale = Vector3.one * 0.55f; f.localRotation = Quaternion.Euler(0, 0, 180f); if (!QuestArt.Model("Feather", f)) EaglesPart.DrawFeather(f); Play("desk_slot", slot.position); if (In < 3) { S.State.Progress(); return; }
            S.Finish(Step); S.StartCoroutine(Grind());
        }
        IEnumerator Grind() { yield return new WaitForSeconds(1.2f); Play2D("wall_grind"); S.Say("A WALL SINKS", S.Vault && !S.Vault.IsOpen ? "Far below, in the vault behind the bolted door" : "Far below, at the back of the vault", 1f); Services.Vfx.Shake(Hero.transform.position, 0.6f, 12f); Wall.Open(6f); }

        public override void Tick(float dt, float now)
        {
            if (_lock.enabled) _lock.intensity = 0.5f + 0.5f * Mathf.Sin(now * 2.4f); if (_inside.enabled) _inside.intensity = 1.1f + 0.4f * Mathf.PerlinNoise(now * 3f, 0f);
            var a = Opened && !Wall.IsOpen ? S.Lantern.ShowsAt(_ash.transform.position) : 0f; if (Mathf.Abs(a - _ashColour.a) > 0.01f) { _ashColour.a = a; _ash.color = _ashColour; }
        }
        public override QuestMark Next()
        {
            if (!Opened) return _desk; if (In + S.Feathers < 3) return null;      // the eagles have the next word
            return _desk;
        }
        public override void Solve() { if (!Opened) Open(); while (In < 3) Lay(); }
    }
}
