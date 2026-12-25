using System.Collections;
using UnityEngine;

namespace Hardscope
{
    /// <summary>Eyes in the paintings. In five portraits somebody watches, and looks away when one aims. Ten eyes put out: a sixth painting swings open, and on a shelf behind it stands a tonic he does not have yet.</summary>
    public sealed class EyesSecret : SmallSecret
    {
        public const int Pictures = 5; public override string[] Needs => new[] { "eyes_1", "eyes_prize" };
        public QuestEye[] Eyes { get; } = new QuestEye[Pictures * 2]; public bool Open { get; private set; } public QuestSpot Spot { get; private set; } public QuestMark Prize { get; private set; }
        Transform _door, _shelf; Quaternion _shut; float _swing; Light _light; ZmPerks.Info _perk; ZmBottle _bottle; GameObject _machine; bool _taken;

        public override void Build()
        {
            for (var i = 0; i < Pictures; i++)
            {
                var id = "eyes_" + (i + 1); if (!S.Has(id)) continue;
                var t = S.Put(S.Mark(id), id); var m = QuestArt.Model("EyePortrait" + (i + 1), t); var l = QuestArt.Part(m, "EyeL"); var r = QuestArt.Part(m, "EyeR"); if (!l || !r) Sketch(t, out l, out r);
                var k = i; Eyes[i * 2] = QuestEye.Make(l, Width(l), () => Gone(k)); Eyes[i * 2 + 1] = QuestEye.Make(r, Width(r), () => Gone(k));
            }
            Prize = S.Mark("eyes_prize"); var p = S.Put(Prize, "eyes_prize"); var six = QuestArt.Model("EyePortrait6", p); _door = QuestArt.Part(six, "Door"); _shelf = QuestArt.Part(six, "Shelf");
            if (!_door) { _door = QuestArt.Pivot(p, "Door", new Vector3(0.38f, 1.45f, 0.03f)); QuestArt.Block(_door, "Frame", PrimitiveType.Cube, new Vector3(-0.38f, 0, 0), new Vector3(0.8f, 1f, 0.05f), QuestArt.Brass); QuestArt.Block(_door, "Paint", PrimitiveType.Cube, new Vector3(-0.38f, 0, 0.028f), new Vector3(0.66f, 0.86f, 0.004f), new Color(0.05f, 0.04f, 0.035f)); }
            if (!_shelf) _shelf = QuestArt.Pivot(p, "Shelf", new Vector3(0, 1.12f, -0.1f)); _shut = _door.localRotation; _light = QuestArt.Lamp(_shelf, new Vector3(0, 0.4f, 0.15f), QuestArt.Gold, 0f, 2.5f); _light.enabled = false;
            Spot = QuestSpot.On(p, "Tonic", p.InverseTransformPoint(_shelf.position) + new Vector3(0, 0.12f, 0.25f), new Vector3(0.9f, 0.9f, 0.7f), () => Open && !_taken && _swing >= 1f && _bottle ? "Drink it" : null, Drinks);
        }
        static float Width(Transform t) => t.localScale.x is > 0.03f and < 0.3f ? t.localScale.x : 0.075f;
        /// <summary>Until the painter is done: a pale face in the dark.</summary>
        static void Sketch(Transform t, out Transform l, out Transform r)
        {
            QuestArt.Block(t, "Frame", PrimitiveType.Cube, new Vector3(0, 1.75f, 0.03f), new Vector3(0.86f, 1.12f, 0.05f), QuestArt.Brass); QuestArt.Block(t, "Paint", PrimitiveType.Cube, new Vector3(0, 1.75f, 0.058f), new Vector3(0.72f, 0.98f, 0.004f), new Color(0.05f, 0.035f, 0.03f)); QuestArt.Block(t, "Face", PrimitiveType.Sphere, new Vector3(0, 1.84f, 0.06f), new Vector3(0.36f, 0.48f, 0.012f), new Color(0.42f, 0.35f, 0.28f));
            l = QuestArt.Pivot(t, "EyeL", new Vector3(0.078f, 1.89f, 0.07f)); r = QuestArt.Pivot(t, "EyeR", new Vector3(-0.078f, 1.89f, 0.07f));
        }

        void Gone(int picture)
        {
            var left = 0; foreach (var e in Eyes) if (e && e.IsAlive) left++;
            if (left > 0) { var a = Eyes[picture * 2]; if (left == Eyes.Length - 1) S.Say("AN EYE GOES OUT", "The other one still follows you"); if (!a.IsAlive && !Eyes[picture * 2 + 1].IsAlive) { Play("sigh", a.transform.position, 0.7f, 1.25f); S.Say("IT SEES NOTHING MORE", (left / 2) switch { 4 => "Four others still watch", 3 => "Three others still watch", 2 => "Two others still watch", _ => "One other still watches" }); } return; }
            Open = Found = true; Pay(); S.Say("NOBODY WATCHES ANY MORE", "A painting opens in the Cross Hall", 0.8f, AnnounceKind.Good); Play("painting_open", Prize.Point(0, 1.5f, 0.2f)); if (FromHero(Prize.At) > 12f) Play2D("painting_open", 0.5f); _light.enabled = true;
        }

        /// <summary>One he does not have. With all six in him a Resupply lies before it instead.</summary>
        void Pour()
        {
            if (_bottle) Object.Destroy(_bottle.gameObject); if (_machine) Object.Destroy(_machine);
            var free = System.Array.FindAll(ZmPerks.All, p => !Mode.Perks.Has(p.Id) && (p.Id != ZmPerks.SecondWind || Mode.Perks.SecondWindsSold < ZmPerks.SecondWindLimit)); if (free.Length == 0) { _taken = true; Mode.PowerUps.Drop(ZmPowerUp.Resupply, Prize.Point(0, 0, 0.8f)); return; }
            // The glass comes from the machine that sells it: a copy of it that nobody sees.
            _perk = free[Random.Range(0, free.Length)]; _machine = ZmArt.Spawn("Perk_" + _perk.Id, _shelf, Vector3.one * 0.01f); foreach (var x in _machine.GetComponentsInChildren<MonoBehaviour>()) x.enabled = false; foreach (var x in _machine.GetComponentsInChildren<Light>()) x.enabled = false; foreach (var x in _machine.GetComponentsInChildren<Collider>()) x.enabled = false; foreach (var x in _machine.GetComponentsInChildren<Renderer>()) x.enabled = false;
            _bottle = ZmBottle.Make(_perk, _machine, Vector3.zero); _bottle.Stand(0f); _light.color = _perk.Light;
        }
        void Drinks() { _taken = true; var b = _bottle; _bottle = null; Mode.Player.PlayDrink(b); S.StartCoroutine(Works(_perk)); }
        IEnumerator Works(ZmPerks.Info perk) { yield return new WaitForSeconds(Drink.Empty); while (!Mode.HeroUp && Mode.Phase == MatchPhase.Playing) yield return null; if (Mode.HeroUp) Mode.Perks.Grant(perk); _light.enabled = false; yield return new WaitForSeconds(1f); if (_machine) Object.Destroy(_machine); }

        public override void Tick(float dt, float now)
        {
            if (!Open || _taken) return; if (_swing < 1f) { _swing = Mathf.Min(1f, _swing + dt / 1.6f); _door.localRotation = _shut * Quaternion.Euler(0, 112f * Mathf.SmoothStep(0f, 1f, _swing), 0); _light.intensity = 1.6f * _swing; }
            if (!_bottle || Mode.Perks.Has(_perk.Id)) Pour();
        }
        public override void Solve() { foreach (var e in Eyes) if (e && e.IsAlive) e.ApplyDamage(new DamageInfo { Amount = 10f, Attacker = Hero, Type = DamageType.Bullet }); }
    }
}
