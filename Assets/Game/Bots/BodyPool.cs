using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Soldier bodies outlive the life they were used for: a corpse stays where it fell while its owner respawns in another body.</summary>
    public static class BodyPool
    {
        const float CorpseSeconds = 10.1f; const int MaxCorpses = 12; // the soldier lies for 9 s, then fades for one
        struct Corpse { public SoldierVisual Body; public float Until; }
        static readonly List<SoldierVisual> Free = new(); static readonly List<Corpse> Corpses = new(); static readonly Dictionary<SoldierVisual, Hitbox[]> Boxes = new(); static SoldierVisual _prefab; static bool _looked;

        public static SoldierVisual Get(Actor owner, int skin) => Get(owner, owner.transform, owner.Team, skin);
        /// <summary>A body nobody owns, for replays. Bullets pass through it.</summary>
        public static SoldierVisual Puppet(Transform parent, Team team, int skin) => Get(null, parent, team, skin);
        static SoldierVisual Get(Actor owner, Transform parent, Team team, int skin)
        {
            SoldierVisual b = null;
            while (Free.Count > 0 && !b) { b = Free[^1]; Free.RemoveAt(Free.Count - 1); }
            if (!b)
            {
                if (!_looked) { _prefab = Resources.Load<SoldierVisual>("Soldier"); _looked = true; }
                b = _prefab ? Object.Instantiate(_prefab, parent) : StandInSoldier.Build(parent); Boxes[b] = b.GetComponentsInChildren<Hitbox>(true);
            }
            var t = b.transform; t.SetParent(parent, false); t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; b.gameObject.SetActive(true);
            foreach (var h in Boxes[b]) h.Owner = owner;
            b.Revive(); if (team == Team.None) { team = skin % 2 == 0 ? Team.Alpha : Team.Bravo; skin /= 2; } // free-for-all: a mixed crowd
            b.SetSkin(team, skin); b.SetVisible(true); return b;
        }
        /// <summary>How many have been left lying so far.</summary>
        public static int Falls { get; private set; }
        /// <summary>Lets a body fall and stay a while.</summary>
        public static void Leave(SoldierVisual b, in KillInfo kill)
        {
            Falls++;
            if (!BotWorld.Exists || !Boxes.TryGetValue(b, out var boxes)) { Object.Destroy(b.gameObject); return; }
            foreach (var h in boxes) h.Owner = null; b.transform.SetParent(BotWorld.Instance.transform, true); b.Die(kill); Corpses.Add(new Corpse { Body = b, Until = Time.time + CorpseSeconds });
            if (Corpses.Count > MaxCorpses) { Return(Corpses[0].Body); Corpses.RemoveAt(0); }
        }
        /// <summary>Back on the shelf. While a scene unloads the pool may be gone before the things that borrowed from it: then the body simply goes too.</summary>
        public static void Return(SoldierVisual b)
        {
            if (!b) return; if (!BotWorld.Exists || !Boxes.TryGetValue(b, out var boxes)) { Object.Destroy(b.gameObject); return; }
            foreach (var h in boxes) h.Owner = null; b.SetVisible(false); b.transform.SetParent(BotWorld.Instance.transform, false); b.gameObject.SetActive(false); Free.Add(b); // SetVisible also hides the gun it dropped
        }
        public static void Tick(float now) { while (Corpses.Count > 0 && now > Corpses[0].Until) { Return(Corpses[0].Body); Corpses.RemoveAt(0); } }
        /// <summary>Hides or shows the fallen, so a replay does not show a corpse before the death.</summary>
        public static void ShowCorpses(bool on) { foreach (var c in Corpses) if (c.Body) c.Body.SetVisible(on); }
        public static void Clear() { Free.Clear(); Corpses.Clear(); Boxes.Clear(); _prefab = null; _looked = false; }
    }
}
