using System.Collections.Generic;
using UnityEngine;

namespace Hardscope
{
    /// <summary>A pretend match and player, enough to drive every part of the interface without the other modules.</summary>
    public class FakeGame : IMatch, IPlayer
    {
        public class Flag : IObjective { public string Label { get; set; } public Vector3 Position { get; set; } public Team Owner { get; set; } public Team Capturing { get; set; } public float Progress { get; set; } }
        public GameMode Mode { get; set; } = GameMode.TeamDeathmatch; public MatchPhase Phase { get; set; } = MatchPhase.Playing; public string ModeName { get; set; } = "Team Deathmatch"; public float TimeLeft { get; set; } = 372; public int ScoreLimit { get; set; } = 75;
        public int A = 42, B = 38; public int ScoreOf(Team t) => t == Team.Alpha ? A : B; public readonly List<Actor> Actors = new(); public readonly List<IObjective> Flags = new(); public IReadOnlyList<Actor> Players => Actors; public IReadOnlyList<IObjective> Objectives => Flags; public string ResultTitle { get; set; } = "Victory";
        public Loadout Spawned; public void RequestSpawn(Loadout l) => Spawned = l;

        public Actor Actor { get; private set; } public Camera Camera { get; set; } public PlayerModifiers Modifiers { get; } = new(); public WeaponDef CurrentWeapon => HudState.Weapon; public bool CurrentUpgraded => HudState.Upgraded;
        public void Spawn(Vector3 p, float y, Loadout l) { } public void Teleport(Vector3 p, float y) { } public void SetFrozen(bool f, bool a) { } public void GiveWeapon(WeaponDef w, bool u, bool s) { } public bool HasWeapon(string id) => false; public void RemoveCurrentWeapon() { } public void RefillAmmo(bool r) { } public void AddAmmo(string w, int r) { } public void SetWeaponSlots(int s) { } public void SetGrenades(LethalType l, int a, TacticalType t, int b) { } public void PlayGesture(string id, float s) { } public void Flash(float s, float t) { }

        static readonly string[] Names = { "Kestrel", "Halvard", "Voss", "Marlow", "Okoro", "Dace", "Bristow", "Tamsin", "Renko", "Iverson", "Calloway" };
        public WeaponDef Rifle, Sniper;
        public FakeActor this[int i] => (FakeActor)Actors[i];

        public FakeGame(Camera cam)
        {
            Camera = cam; Rifle = Gun("carbine", "VK-4 Carbine", WeaponClass.AssaultRifle, 30, 90); Sniper = Gun("longbow", "Longbow .338", WeaponClass.Sniper, 5, 25); Sniper.adsZoom2 = 8; var rng = new System.Random(4);
            for (var i = 0; i < 12; i++)
            {
                var a = new GameObject(i == 0 ? "You" : Names[i - 1]).AddComponent<FakeActor>(); a.DisplayName = i == 0 ? "Player" : Names[i - 1]; a.Team = i < 6 ? Team.Alpha : Team.Bravo; a.Me = i == 0; a.Yaw = rng.Next(360); a.transform.position = i == 0 ? cam.transform.position - Vector3.up * 1.6f : cam.transform.position + new Vector3(rng.Next(-22, 23), -1.6f, rng.Next(-8, 26));
                a.Stats.Kills = i == 0 ? 17 : rng.Next(3, 16); a.Stats.Deaths = rng.Next(4, 14); a.Stats.Assists = rng.Next(0, 7); a.Stats.Score = a.Stats.Kills * 100 + a.Stats.Assists * 25; a.Stats.Headshots = rng.Next(0, 5); a.Stats.BestStreak = 7; Actors.Add(a);
            }
            Actor = Actors[0]; Local.Player = this; Local.View = cam; Match.Current = this; HudState.Clear(); HudState.Visible = HudState.Alive = true; Arm(Rifle, 30, 90); HudState.Lethal = LethalType.Frag; HudState.LethalCount = 1; HudState.Tactical = TacticalType.Flash; HudState.TacticalCount = 2; HudState.SpreadDegrees = 2.2f;
            foreach (var (id, n) in new[] { ("recon", 3), ("mortar", 5), ("gunship", 7), ("nuke", 25) }) HudState.Streaks.Add(new HudState.StreakSlot { Id = id, Title = id, Needed = n });
        }
        public static WeaponDef Gun(string id, string name, WeaponClass c, int mag, int reserve)
        {
            var w = WeaponCatalog.Get(id); if (w) return w; w = ScriptableObject.CreateInstance<WeaponDef>(); w.id = w.name = id; w.displayName = name; w.weaponClass = c; w.magSize = mag; w.reserveAmmo = reserve; return w;
        }
        public static void Arm(WeaponDef w, int mag, int reserve) { HudState.Weapon = w; HudState.Mag = mag; HudState.MagSize = w.magSize; HudState.Reserve = reserve; }
        public void Kill(Actor by, Actor who, HitZone zone, WeaponDef w, DamageType type = DamageType.Bullet, Actor assist = null, float distance = 41) => GameEvents.RaiseKilled(new KillInfo { Killer = by, Victim = who, Assister = assist, Final = new DamageInfo { Attacker = by, Zone = zone, Weapon = w, Type = type, Distance = distance } });
        public void Hit(Actor by, Actor who, HitZone zone, bool killed, float amount = 34) => GameEvents.RaiseDamaged(new DamageEvent { Victim = who, Killed = killed, Info = new DamageInfo { Attacker = by, Zone = zone, Weapon = Rifle, Amount = amount, Type = DamageType.Bullet, ShotId = Ballistics.NextShotId() } });
    }
}
