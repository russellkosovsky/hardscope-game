using UnityEngine;

namespace Hardscope
{
    /// <summary>Perks and power-ups change these; movement and weapons read them. 1 = normal.</summary>
    public class PlayerModifiers
    {
        public float Move = 1f, Sprint = 1f, Reload = 1f, FireRate = 1f, Damage = 1f, AdsSpeed = 1f, Sway = 1f, HeadshotDamage = 1f, Regen = 1f, ExplosiveTaken = 1f, Footsteps = 1f;
        public bool Deathblow, InfiniteAmmo;
        /// <summary>This life stays off the enemy's Recon (the Ghost perk).</summary>
        public bool Ghost;
        public void Clear() { Move = Sprint = Reload = FireRate = Damage = AdsSpeed = Sway = HeadshotDamage = Regen = ExplosiveTaken = Footsteps = 1f; Deathblow = InfiniteAmmo = Ghost = false; }
    }

    /// <summary>What modes can do to the local player. Implemented by PlayerActor on the player prefab (Resources/Player).</summary>
    public interface IPlayer
    {
        Actor Actor { get; }
        Camera Camera { get; }
        PlayerModifiers Modifiers { get; }
        /// <summary>Alive, at this pose, full health, with this loadout. Resets velocity and weapons.</summary>
        void Spawn(Vector3 position, float yaw, Loadout loadout);
        void Teleport(Vector3 position, float yaw);
        /// <summary>Look and shoot are blocked while frozen (menus, countdown). Look can stay free.</summary>
        void SetFrozen(bool frozen, bool allowLook = false);
        /// <summary>Puts a weapon in hand. In Zombies it replaces the held weapon when both slots are full (3 with a perk).</summary>
        void GiveWeapon(WeaponDef weapon, bool upgraded = false, bool switchTo = true);
        bool HasWeapon(string id);
        void RemoveCurrentWeapon();
        WeaponDef CurrentWeapon { get; }
        bool CurrentUpgraded { get; }
        /// <summary>Fills reserves; with refillMagazines also the magazines and grenades.</summary>
        void RefillAmmo(bool refillMagazines);
        void AddAmmo(string weaponId, int rounds);
        /// <summary>False when the player carries this weapon and its reserve is already full, so nobody sells them ammunition they cannot take.</summary>
        bool NeedsAmmo(string weaponId) => true;
        void SetWeaponSlots(int slots);
        void SetGrenades(LethalType lethal, int lethalCount, TacticalType tactical, int tacticalCount);
        /// <summary>Plays a first-person "drink / use" gesture that hides the gun for this long.</summary>
        void PlayGesture(string id, float seconds);
        /// <summary>Takes this bottle, drinks it and throws it away, in Drink.Length seconds. It belongs to the player from then on.</summary>
        void PlayDrink(Drink bottle) { PlayGesture("drink", Drink.Length); if (bottle) UnityEngine.Object.Destroy(bottle.gameObject); }
        void Flash(float strength, float seconds);
        /// <summary>Zombies: knocked down until called with false. Forced prone, crawling at about 0.8 m/s, no jump, sprint or slide, can still look, shoot and reload. The mode handles health.</summary>
        void SetDowned(bool downed) { }
        /// <summary>A replay shows the player as one of its puppets and another gun in the hands: gun and body of the real one are out of the picture meanwhile.</summary>
        void SetHidden(bool hidden) { }
        /// <summary>Takes this in the left hand and holds it up, until called with null. Its origin is where the fingers close, -Y hangs down; it stays the property of whoever gave it. A pistol stays in the right hand, anything bigger is put away until the hand is free again.</summary>
        void Carry(Transform thing) { }
        /// <summary>While carrying: the player has reached for a gun that needs both hands. Whoever gave the thing takes it back, then the gun comes.</summary>
        bool HandWanted => false;
    }

    /// <summary>The view through a sniper scope, laid over the screen. The player prefab carries it; a replay makes itself a copy.</summary>
    public interface IScope
    {
        /// <summary>Once a frame. Nothing is shown without a gun, without a scope on it, or before it is at the eye. turning: degrees a second to the right and up; the dark edge lags behind it.</summary>
        void Tick(WeaponDef gun, float ads, float zoom, Vector2 turning, float dt);
    }

    public static class Local
    {
        /// <summary>The human, or null (menu, spectating, harness).</summary>
        public static IPlayer Player;
        public static Actor Actor => Player?.Actor;
        /// <summary>The camera gameplay should consider the listener/viewer. Never null during a match.</summary>
        public static Camera View;
        /// <summary>The lens the gun and hands are seen through: a camera beside the player's that never draws, it only says where from, how wide, how near and how far. GunPass draws the layer Viewmodel with it into the picture of the camera beside it. Null = no gun.</summary>
        public static Camera Gun;
        /// <summary>The tactical key went down and there is nothing tactical in the pocket (always so in Zombies): free for whatever a map gives the player.</summary>
        public static event System.Action SpareKey; public static void RaiseSpareKey() => SpareKey?.Invoke();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Player = null; View = Gun = null; SpareKey = null; }
    }

    /// <summary>Usable things: doors, wall-buys, perks, box, boards. Put on a collider in Layers.Interact (trigger).</summary>
    public interface IInteractable
    {
        /// <summary>Text after the key hint, or null/empty when there is nothing to do now.</summary>
        string Prompt(Actor user);
        /// <summary>0 = press. Above 0 = hold this long. Boards repeat while held.</summary>
        float HoldSeconds { get; }
        bool RepeatWhileHeld { get; }
        void Interact(Actor user);
    }
}
