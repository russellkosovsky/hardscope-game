using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// The whole armoury as numbers, side by side, so it can be tuned as a set. Edit here, then run Hardscope/Weapons/Write Data.
    /// Time to kill at 100 health (body shots): VK-4 231 ms to 32 m. KR-74 281 ms, 188 with one headshot, to 55 m. SMG-45 250, 167 with one headshot, inside 12 m. MX-9 189 ms inside 10 m.
    /// </summary>
    public static class WeaponTuning
    {
        public const string HandTablePath = "docs/HAPTICS_WEAPONS.md";
        const string Defs = "Assets/Game/Weapons/Defs", Catalog = "Assets/Game/Weapons/Resources/WeaponCatalog.asset";

        public class Tune
        {
            public string id; public Action<WeaponDef> set; public WeaponDef def;
            /// <summary>Metres from the eye to the rear sight or optic when aiming.</summary>
            public float eyeRelief = 0.16f;
            /// <summary>Sprint pose: how far the right hand moves and how the gun turns around it.</summary>
            public Vector3 sprintShift = new(-0.02f, -0.02f, -0.03f), sprintEuler = new(6, -36, 14);
        }

        /// <summary>
        /// The gun in the hand: trigger weight, reset, kick, tail, and why. Also written to docs/HAPTICS_WEAPONS.md.
        /// Above 1.2 only where at least 0.3 s passes between shots. Fast guns: the tail ends before the next shot. The heavier the gun, the deeper the reset, so holding fire stays easy.
        /// </summary>
        static readonly (string id, float weight, float reset, float kick, float tail, string why)[] Hand =
        {
            ("longbow", .80f, .65f, .84f, .30f, "Match trigger: light, crisp, no surprise in a quickscope. Then a .338 that rolls on through the bolt"),
            ("warden", .75f, .68f, .72f, .22f, "Lightest rifle trigger there is, for the fastest scope. Snaps rather than booms"),
            ("reaper", 1.15f, .50f, 1f, .45f, "Service trigger on a .50. The hardest hit, and the longest to fade of anything that burns powder"),
            ("carbine", 1f, .58f, .40f, .05f, "The yardstick: standard trigger, clean even taps"),
            ("ak", 1.1f, .52f, .50f, .07f, "Rougher and heavier than the VK-4, and slow enough to feel every round"),
            ("smg45", .92f, .63f, .36f, .05f, "Light with a short reset; soft, round .45 pushes"),
            ("smg9", .85f, .69f, .26f, .03f, "Barely a trigger. 950 rounds a minute become a buzz, so each one is small and dry"),
            ("lmg", 1.15f, .45f, .60f, .09f, "Heavy to start, easy to hold. The tail nearly fills the gap to the next shot: a deep, steady hammer"),
            ("spx", 1.3f, .48f, .90f, .20f, "Heavy pull, one great shove, then the pump"),
            ("sawnoff", 1.2f, .50f, 1f, .26f, "Two stiff triggers, still quick enough for both barrels. Hits as hard as the .50, over sooner"),
            ("p9", 1f, .62f, .42f, .05f, "An ordinary service pistol: tap as fast as you like"),
            ("r357", 1.42f, .45f, .76f, .16f, "Double action: the trigger also turns the cylinder. Long, heavy, and worth it"),
            ("gl6", 1.35f, .48f, .66f, .18f, "Stiff launcher trigger, a hollow thump instead of a crack"),
            ("inferno", .95f, .40f, .12f, .08f, "A valve, not a trigger: stays open until really let go. Kick and tail are not used: its roar is a held rumble set by the flame (SpecialFire.cs)"),
            ("arc", .88f, .70f, .62f, .55f, "An electric switch, no spring behind it. The jolt is medium, the discharge tingles on for half a second"),
            ("knife", .80f, .70f, .10f, 0f, "No trigger to fight. Kick and tail are not used: swing and hit are the melee moments of the haptics engine"),
        };

        static Vector2 V(float x, float y) => new(x, y);
        static DamagePoint[] Falloff(params float[] p) => Enumerable.Range(0, p.Length / 2).Select(i => new DamagePoint(p[i * 2], p[i * 2 + 1])).ToArray();

        static readonly Tune[] Table =
        {
            new() { id = "carbine", eyeRelief = 0.115f, set = d =>
            {
                d.displayName = "VK-4 Carbine"; d.weaponClass = WeaponClass.AssaultRifle; d.fireMode = FireMode.Auto; d.rpm = 780; d.magSize = 30; d.reserveAmmo = 120;
                d.damageByRange = Falloff(0, 28, 32, 28, 50, 22, 80, 19); d.headMul = 1.4f; d.neckMul = 1.2f; d.penetrationCm = 28;
                d.adsInTime = 0.21f; d.adsOutTime = 0.16f; d.sprintOutTime = 0.18f; d.drawTime = 0.42f; d.holsterTime = 0.25f; d.reloadTime = 1.85f; d.reloadEmptyTime = 2.2f; d.moveScale = 0.96f; d.adsMoveScale = 0.68f;
                d.hipSpread = 2.6f; d.hipSpreadMax = 6f; d.spreadPerShot = 0.32f; d.spreadRecovery = 13; d.moveSpreadAdd = 1.1f; d.airSpreadAdd = 1.6f;
                // Straight up for three, a lean to the right, then a slow weave.
                d.recoilPattern = new[] { V(0, .46f), V(.02f, .44f), V(-.04f, .42f), V(.08f, .40f), V(.15f, .36f), V(.19f, .32f), V(.14f, .29f), V(.04f, .28f), V(-.10f, .27f), V(-.19f, .26f), V(-.22f, .25f), V(-.13f, .25f), V(.03f, .25f), V(.16f, .25f), V(.15f, .25f), V(-.02f, .25f), V(-.16f, .25f) };
                d.recoilNoise = V(.07f, .05f); d.recoilRecovery = 15; d.gunKick = new Vector3(.028f, .9f, .8f); d.cameraShake = .22f; d.adsZoom = 1.35f;
                d.botRange = V(6, 42); d.botBurst = new Vector2Int(3, 7); d.wallCost = 1200; d.boxWeight = 1; d.zombiesDamageMul = 3.3f; d.zombiesReserve = 210; d.forgeName = "Carbon Dated"; d.forgeMagMul = 1.5f;
            } },
            new() { id = "longbow", eyeRelief = 0.085f, set = d =>
            {
                d.displayName = "Longbow .338"; d.weaponClass = WeaponClass.Sniper; d.fireMode = FireMode.Bolt; d.rpm = 62; d.magSize = 5; d.reserveAmmo = 25;
                d.damageByRange = Falloff(0, 112, 120, 112, 200, 104); d.headMul = 1.6f; d.neckMul = 1.4f; d.chestMul = 1; d.stomachMul = .84f; d.armMul = .8f; d.legMul = .74f; d.penetrationCm = 70; d.maxPierce = 3; d.maxRange = 600;
                d.adsInTime = 0.24f; d.adsOutTime = 0.16f; d.sprintOutTime = 0.2f; d.drawTime = 0.48f; d.holsterTime = 0.24f; d.reloadTime = 2.2f; d.reloadEmptyTime = 2.9f; d.rechamberTime = 0.85f; d.moveScale = 0.94f; d.adsMoveScale = 0.55f;
                d.hipSpread = 4.6f; d.hipSpreadMax = 8f; d.spreadPerShot = 2; d.spreadRecovery = 10; d.moveSpreadAdd = 1.2f; d.airSpreadAdd = 1.6f;
                d.recoilPattern = new[] { V(.35f, 3.1f) }; d.recoilNoise = V(.25f, .3f); d.hipRecoilMul = .9f; d.recoilRecovery = 11; d.gunKick = new Vector3(.075f, 4.5f, 2.5f); d.cameraShake = .75f;
                d.adsZoom = 5; d.adsZoom2 = 8; d.scopeOverlay = true; d.scopeInAt = 0.7f; d.accurateAt = 0.8f; d.swayDegrees = 0.32f; d.swayDelay = 0.6f;
                d.muzzleFx = "muzzle/sniper"; d.tracerFx = "tracer/sniper"; d.shellFx = "shell/sniper"; d.loudness = 95; d.botRange = V(18, 90); d.botBurst = new Vector2Int(1, 1);
                d.wallCost = 1500; d.boxWeight = .9f; d.zombiesDamageMul = 9; d.zombiesReserve = 45; d.forgeName = "Agincourt"; d.forgeMagMul = 1.6f;
            } },
            new() { id = "p9", eyeRelief = 0.27f, sprintShift = new Vector3(0, -.03f, -.04f), sprintEuler = new Vector3(-22, -14, 6), set = d =>
            {
                d.displayName = "P9"; d.weaponClass = WeaponClass.Pistol; d.isSecondary = true; d.fireMode = FireMode.Semi; d.rpm = 450; d.magSize = 15; d.reserveAmmo = 45;
                d.damageByRange = Falloff(0, 27, 12, 27, 25, 20, 45, 16); d.headMul = 1.5f; d.neckMul = 1.2f; d.penetrationCm = 14;
                d.adsInTime = 0.13f; d.adsOutTime = 0.11f; d.sprintOutTime = 0.1f; d.drawTime = 0.28f; d.holsterTime = 0.18f; d.reloadTime = 1.35f; d.reloadEmptyTime = 1.65f; d.moveScale = 1.02f; d.adsMoveScale = 0.86f;
                d.hipSpread = 1.9f; d.hipSpreadMax = 5; d.spreadPerShot = .55f; d.spreadRecovery = 14; d.moveSpreadAdd = .8f; d.airSpreadAdd = 1.2f;
                d.recoilPattern = new[] { V(.05f, .75f), V(-.10f, .72f), V(.14f, .70f), V(-.16f, .70f), V(.12f, .70f) }; d.recoilNoise = V(.1f, .06f); d.recoilRecovery = 18; d.gunKick = new Vector3(.03f, 3.2f, 1.2f); d.cameraShake = .2f; d.adsZoom = 1.15f;
                d.muzzleFx = "muzzle/pistol"; d.shellFx = "shell/pistol"; d.loudness = 45; d.botRange = V(3, 22); d.botBurst = new Vector2Int(2, 5);
                d.wallCost = 250; d.inCrate = false; d.zombiesDamageMul = 1.6f; d.zombiesReserve = 90; d.forgeName = "Plan B"; d.forgeDamageMul = 5.5f; d.forgeMagMul = 1.4f;
            } },
            new() { id = "ak", eyeRelief = 0.17f, set = d =>
            {
                d.displayName = "KR-74"; d.weaponClass = WeaponClass.AssaultRifle; d.fireMode = FireMode.Auto; d.rpm = 640; d.magSize = 30; d.reserveAmmo = 120;
                d.damageByRange = Falloff(0, 32, 55, 32, 75, 25, 110, 22); d.headMul = 1.4f; d.neckMul = 1.2f; d.penetrationCm = 38;
                d.adsInTime = 0.25f; d.adsOutTime = 0.18f; d.sprintOutTime = 0.21f; d.drawTime = 0.46f; d.holsterTime = 0.26f; d.reloadTime = 2.05f; d.reloadEmptyTime = 2.7f; d.moveScale = 0.95f; d.adsMoveScale = 0.62f;
                d.hipSpread = 3; d.hipSpreadMax = 6.8f; d.spreadPerShot = 0.4f; d.spreadRecovery = 12; d.moveSpreadAdd = 1.2f; d.airSpreadAdd = 1.7f;
                // Climbs hard, pulls left first, then swings right and hangs there.
                d.recoilPattern = new[] { V(.05f, .72f), V(-.08f, .68f), V(-.18f, .63f), V(-.26f, .57f), V(-.22f, .52f), V(-.06f, .48f), V(.14f, .45f), V(.30f, .42f), V(.36f, .40f), V(.28f, .38f), V(.10f, .38f), V(-.14f, .38f), V(-.28f, .38f), V(-.26f, .38f), V(-.06f, .38f), V(.20f, .38f), V(.26f, .38f) };
                d.recoilNoise = V(.1f, .07f); d.recoilRecovery = 13; d.gunKick = new Vector3(.042f, 1.7f, 1.4f); d.cameraShake = .36f; d.adsZoom = 1.25f;
                d.botRange = V(8, 55); d.botBurst = new Vector2Int(2, 5); d.wallCost = 1400; d.boxWeight = 1; d.zombiesDamageMul = 3.6f; d.zombiesReserve = 180; d.forgeName = "Kremlin Gremlin";
            } },
            new() { id = "smg45", eyeRelief = 0.15f, set = d =>
            {
                d.displayName = "SMG-45"; d.weaponClass = WeaponClass.Smg; d.fireMode = FireMode.Auto; d.rpm = 720; d.magSize = 25; d.reserveAmmo = 125;
                d.damageByRange = Falloff(0, 30, 12, 30, 24, 21, 45, 17); d.headMul = 1.45f; d.neckMul = 1.2f; d.penetrationCm = 18;
                d.adsInTime = 0.18f; d.adsOutTime = 0.14f; d.sprintOutTime = 0.12f; d.drawTime = 0.36f; d.holsterTime = 0.22f; d.reloadTime = 1.75f; d.reloadEmptyTime = 2.25f; d.moveScale = 1; d.adsMoveScale = 0.8f;
                d.hipSpread = 1.9f; d.hipSpreadMax = 4.8f; d.spreadPerShot = 0.26f; d.spreadRecovery = 14; d.moveSpreadAdd = .7f; d.airSpreadAdd = 1.1f;
                d.recoilPattern = new[] { V(0, .42f), V(-.05f, .40f), V(-.10f, .38f), V(-.08f, .35f), V(.04f, .32f), V(.14f, .30f), V(.18f, .29f), V(.10f, .28f), V(-.04f, .28f), V(-.15f, .28f), V(-.12f, .28f), V(.06f, .28f), V(.14f, .28f) };
                d.recoilNoise = V(.08f, .05f); d.recoilRecovery = 16; d.gunKick = new Vector3(.026f, 1, 1); d.cameraShake = .2f; d.adsZoom = 1.2f; d.muzzleFx = "muzzle/smg"; d.shellFx = "shell/pistol"; d.loudness = 50;
                d.botRange = V(3, 22); d.botBurst = new Vector2Int(4, 9); d.wallCost = 1000; d.boxWeight = 1; d.zombiesDamageMul = 2.8f; d.zombiesReserve = 200; d.forgeName = "Forty-Five Alive"; d.forgeMagMul = 1.6f;
            } },
            new() { id = "smg9", eyeRelief = 0.105f, set = d =>
            {
                d.displayName = "MX-9"; d.weaponClass = WeaponClass.Smg; d.fireMode = FireMode.Auto; d.rpm = 950; d.magSize = 30; d.reserveAmmo = 150;
                d.damageByRange = Falloff(0, 26, 10, 26, 18, 20.5f, 32, 15); d.headMul = 1.3f; d.neckMul = 1.15f; d.penetrationCm = 14;
                d.adsInTime = 0.17f; d.adsOutTime = 0.13f; d.sprintOutTime = 0.11f; d.drawTime = 0.33f; d.holsterTime = 0.2f; d.reloadTime = 1.7f; d.reloadEmptyTime = 2.15f; d.moveScale = 1.03f; d.adsMoveScale = 0.82f;
                d.hipSpread = 1.8f; d.hipSpreadMax = 5; d.spreadPerShot = 0.24f; d.spreadRecovery = 14; d.moveSpreadAdd = .6f; d.airSpreadAdd = 1;
                d.recoilPattern = new[] { V(.02f, .34f), V(.07f, .32f), V(.11f, .30f), V(.13f, .27f), V(.10f, .25f), V(.03f, .24f), V(-.07f, .23f), V(-.15f, .22f), V(-.18f, .22f), V(-.13f, .22f), V(-.02f, .22f), V(.10f, .22f), V(.17f, .22f), V(.12f, .22f), V(-.04f, .22f), V(-.15f, .22f) };
                d.recoilNoise = V(.09f, .05f); d.recoilRecovery = 17; d.gunKick = new Vector3(.02f, .8f, 1); d.cameraShake = .18f; d.adsZoom = 1.25f; d.muzzleFx = "muzzle/smg"; d.shellFx = "shell/pistol"; d.loudness = 50;
                d.botRange = V(2, 18); d.botBurst = new Vector2Int(5, 12); d.wallCost = 1300; d.boxWeight = 1; d.zombiesDamageMul = 2.6f; d.zombiesReserve = 240; d.forgeName = "Cloud Nine"; d.forgeMagMul = 1.7f;
            } },
            new() { id = "warden", eyeRelief = 0.085f, set = d =>
            {
                d.displayName = "Warden 98"; d.weaponClass = WeaponClass.Sniper; d.fireMode = FireMode.Bolt; d.rpm = 70; d.magSize = 6; d.reserveAmmo = 30;
                d.damageByRange = Falloff(0, 104, 55, 104, 75, 94, 140, 88); d.headMul = 1.6f; d.neckMul = 1.35f; d.chestMul = 1; d.stomachMul = .8f; d.armMul = .7f; d.legMul = .65f; d.penetrationCm = 50; d.maxPierce = 2; d.maxRange = 600;
                d.adsInTime = 0.2f; d.adsOutTime = 0.14f; d.sprintOutTime = 0.16f; d.drawTime = 0.4f; d.holsterTime = 0.2f; d.reloadTime = 2.5f; d.reloadEmptyTime = 3.25f; d.rechamberTime = 0.75f; d.moveScale = 0.98f; d.adsMoveScale = 0.64f;
                d.hipSpread = 4; d.hipSpreadMax = 7; d.spreadPerShot = 2; d.spreadRecovery = 11; d.moveSpreadAdd = 1; d.airSpreadAdd = 1.4f;
                d.recoilPattern = new[] { V(-.25f, 2.4f) }; d.recoilNoise = V(.2f, .25f); d.hipRecoilMul = .9f; d.recoilRecovery = 12; d.gunKick = new Vector3(.06f, 3.6f, 2); d.cameraShake = .6f;
                d.adsZoom = 4.5f; d.scopeOverlay = true; d.scopeInAt = 0.7f; d.accurateAt = 0.8f; d.swayDegrees = 0.28f; d.swayDelay = 0.6f;
                d.muzzleFx = "muzzle/sniper"; d.tracerFx = "tracer/sniper"; d.shellFx = "shell/sniper"; d.loudness = 85; d.botRange = V(14, 70); d.botBurst = new Vector2Int(1, 1);
                d.wallCost = 1200; d.boxWeight = .8f; d.zombiesDamageMul = 7; d.zombiesReserve = 48; d.forgeName = "Parole Denied"; d.forgeMagMul = 1.7f;
            } },
            new() { id = "reaper", eyeRelief = 0.1f, set = d =>
            {
                d.displayName = "Reaper .50"; d.weaponClass = WeaponClass.Sniper; d.fireMode = FireMode.Semi; d.rpm = 165; d.magSize = 8; d.reserveAmmo = 24;
                d.damageByRange = Falloff(0, 145, 250, 130); d.headMul = 1.6f; d.neckMul = 1.4f; d.chestMul = 1; d.stomachMul = 1; d.armMul = .68f; d.legMul = .6f; d.penetrationCm = 120; d.maxPierce = 5; d.maxRange = 800;
                d.adsInTime = 0.32f; d.adsOutTime = 0.22f; d.sprintOutTime = 0.28f; d.drawTime = 0.62f; d.holsterTime = 0.32f; d.reloadTime = 2.5f; d.reloadEmptyTime = 3.1f; d.moveScale = 0.87f; d.adsMoveScale = 0.42f;
                d.hipSpread = 6; d.hipSpreadMax = 11; d.spreadPerShot = 3; d.spreadRecovery = 9; d.moveSpreadAdd = 1.6f; d.airSpreadAdd = 2.2f;
                d.recoilPattern = new[] { V(.5f, 4.6f), V(-.7f, 4.4f), V(.9f, 4.4f), V(-.6f, 4.4f) }; d.recoilNoise = V(.4f, .4f); d.hipRecoilMul = 1; d.recoilRecovery = 8; d.gunKick = new Vector3(.1f, 5, 3); d.cameraShake = 1;
                d.adsZoom = 5; d.adsZoom2 = 9; d.scopeOverlay = true; d.scopeInAt = 0.7f; d.accurateAt = 0.8f; d.swayDegrees = 0.45f; d.swayDelay = 0.6f;
                d.muzzleFx = "muzzle/sniper"; d.tracerFx = "tracer/sniper"; d.shellFx = "shell/sniper"; d.loudness = 120; d.botRange = V(25, 100); d.botBurst = new Vector2Int(1, 2);
                d.boxWeight = .7f; d.zombiesDamageMul = 8; d.zombiesReserve = 56; d.forgeName = "Early Retirement"; d.forgeMagMul = 1.5f;
            } },
            new() { id = "spx", eyeRelief = 0.17f, set = d =>
            {
                d.displayName = "SPX-12"; d.weaponClass = WeaponClass.Shotgun; d.fireMode = FireMode.Pump; d.rpm = 85; d.pellets = 8; d.magSize = 7; d.reserveAmmo = 28;
                d.damageByRange = Falloff(0, 19, 7, 19, 13, 11, 22, 5); d.headMul = 1.25f; d.neckMul = 1.1f; d.penetrationCm = 8; d.maxPierce = 1; d.maxRange = 60;
                d.adsInTime = 0.21f; d.adsOutTime = 0.16f; d.sprintOutTime = 0.16f; d.drawTime = 0.42f; d.holsterTime = 0.24f; d.rechamberTime = 0.52f; d.shellReload = true; d.shellStartTime = .32f; d.shellLoopTime = .46f; d.shellEndTime = .34f; d.reloadTime = 3.9f; d.reloadEmptyTime = 3.9f; d.moveScale = 0.97f; d.adsMoveScale = 0.72f;
                d.hipSpread = .4f; d.hipSpreadMax = 1.6f; d.spreadPerShot = .4f; d.moveSpreadAdd = .3f; d.airSpreadAdd = .5f; d.pelletSpread = 2.7f;
                d.recoilPattern = new[] { V(.2f, 2.3f), V(-.3f, 2.3f), V(.35f, 2.3f) }; d.recoilNoise = V(.2f, .2f); d.recoilRecovery = 13; d.gunKick = new Vector3(.085f, 5.2f, 2.6f); d.cameraShake = .8f; d.adsZoom = 1.15f;
                d.muzzleFx = "muzzle/shotgun"; d.shellFx = "shell/shotgun"; d.loudness = 75; d.botRange = V(1, 12); d.botBurst = new Vector2Int(1, 3);
                d.wallCost = 1500; d.boxWeight = 1; d.zombiesDamageMul = 5; d.zombiesReserve = 54; d.forgeName = "Spring Cleaning"; d.forgeMagMul = 1.6f;
            } },
            new() { id = "sawnoff", eyeRelief = 0.19f, sprintShift = new Vector3(0, -.03f, -.04f), sprintEuler = new Vector3(-20, -18, 8), set = d =>
            {
                d.displayName = "Double Deuce"; d.weaponClass = WeaponClass.Shotgun; d.isSecondary = true; d.fireMode = FireMode.Semi; d.rpm = 300; d.pellets = 10; d.magSize = 2; d.reserveAmmo = 20;
                d.damageByRange = Falloff(0, 18, 4, 18, 9, 9, 15, 3); d.headMul = 1.2f; d.neckMul = 1.1f; d.penetrationCm = 6; d.maxRange = 40;
                d.adsInTime = 0.16f; d.adsOutTime = 0.13f; d.sprintOutTime = 0.12f; d.drawTime = 0.32f; d.holsterTime = 0.2f; d.reloadTime = 2.1f; d.reloadEmptyTime = 2.35f; d.moveScale = 1.01f; d.adsMoveScale = 0.85f;
                d.hipSpread = .5f; d.hipSpreadMax = 1.8f; d.spreadPerShot = .5f; d.moveSpreadAdd = .3f; d.airSpreadAdd = .5f; d.pelletSpread = 5;
                d.recoilPattern = new[] { V(.5f, 3.4f), V(-.8f, 3.8f) }; d.recoilNoise = V(.3f, .3f); d.recoilRecovery = 12; d.gunKick = new Vector3(.095f, 7, 4.5f); d.cameraShake = .95f; d.adsZoom = 1.1f;
                d.muzzleFx = "muzzle/shotgun"; d.shellFx = "shell/shotgun"; d.loudness = 75; d.botRange = V(0, 7); d.botBurst = new Vector2Int(1, 2);
                d.wallCost = 750; d.boxWeight = .8f; d.zombiesDamageMul = 6; d.zombiesReserve = 40; d.forgeName = "Double Jeopardy"; d.forgeDamageMul = 3; d.forgeMagMul = 1;
            } },
            new() { id = "lmg", eyeRelief = 0.17f, sprintShift = new Vector3(-.01f, .036f, 0), sprintEuler = new Vector3(-1, -40, 9), set = d =>
            {
                d.displayName = "HMG-60"; d.weaponClass = WeaponClass.Lmg; d.fireMode = FireMode.Auto; d.rpm = 600; d.magSize = 100; d.reserveAmmo = 200;
                d.damageByRange = Falloff(0, 34, 60, 34, 90, 27); d.headMul = 1.4f; d.neckMul = 1.2f; d.armMul = 1; d.penetrationCm = 60; d.maxPierce = 2;
                d.adsInTime = 0.37f; d.adsOutTime = 0.24f; d.sprintOutTime = 0.3f; d.drawTime = 0.7f; d.holsterTime = 0.34f; d.reloadTime = 3.9f; d.reloadEmptyTime = 5; d.moveScale = 0.86f; d.adsMoveScale = 0.42f;
                d.hipSpread = 3.8f; d.hipSpreadMax = 7; d.spreadPerShot = .2f; d.spreadRecovery = 9; d.moveSpreadAdd = 1.8f; d.airSpreadAdd = 2.4f; d.crouchSpreadMul = .6f;
                // Kicks high, then settles into a wide, slow sway you can ride.
                d.recoilPattern = new[] { V(.05f, .68f), V(.10f, .56f), V(.14f, .46f), V(.10f, .38f), V(0, .32f), V(-.12f, .28f), V(-.20f, .26f), V(-.22f, .25f), V(-.14f, .24f), V(0, .24f), V(.15f, .24f), V(.23f, .24f), V(.20f, .24f), V(.08f, .24f), V(-.08f, .24f), V(-.20f, .24f), V(-.20f, .24f) };
                d.recoilNoise = V(.12f, .08f); d.recoilRecovery = 10; d.gunKick = new Vector3(.046f, 1.7f, 1.8f); d.cameraShake = .5f; d.adsZoom = 1.3f; d.muzzleFx = "muzzle/lmg"; d.loudness = 80;
                d.botRange = V(8, 60); d.botBurst = new Vector2Int(6, 16); d.wallCost = 2500; d.boxWeight = .8f; d.zombiesDamageMul = 4; d.zombiesReserve = 300; d.forgeName = "Belt & Suspenders"; d.forgeMagMul = 1.5f;
            } },
            new() { id = "r357", eyeRelief = 0.3f, sprintShift = new Vector3(0, -.03f, -.04f), sprintEuler = new Vector3(-22, -14, 6), set = d =>
            {
                d.displayName = "R-357"; d.weaponClass = WeaponClass.Pistol; d.isSecondary = true; d.fireMode = FireMode.Semi; d.rpm = 170; d.magSize = 6; d.reserveAmmo = 30;
                d.damageByRange = Falloff(0, 58, 20, 58, 38, 38, 60, 34); d.headMul = 1.8f; d.neckMul = 1.3f; d.armMul = .9f; d.legMul = .88f; d.penetrationCm = 34; d.maxPierce = 2;
                d.adsInTime = 0.17f; d.adsOutTime = 0.13f; d.sprintOutTime = 0.13f; d.drawTime = 0.32f; d.holsterTime = 0.2f; d.shellReload = true; d.shellStartTime = .55f; d.shellLoopTime = .34f; d.shellEndTime = .42f; d.reloadTime = 3; d.reloadEmptyTime = 3; d.moveScale = 1; d.adsMoveScale = 0.82f;
                d.hipSpread = 2.1f; d.hipSpreadMax = 6; d.spreadPerShot = 1.6f; d.spreadRecovery = 9; d.moveSpreadAdd = .9f; d.airSpreadAdd = 1.4f;
                d.recoilPattern = new[] { V(.15f, 2.2f), V(-.3f, 2.2f), V(.3f, 2.2f) }; d.recoilNoise = V(.2f, .2f); d.recoilRecovery = 13; d.gunKick = new Vector3(.05f, 7, 2); d.cameraShake = .45f; d.adsZoom = 1.2f;
                d.muzzleFx = "muzzle/pistol"; d.shellFx = ""; d.loudness = 65; d.botRange = V(4, 28); d.botBurst = new Vector2Int(1, 2);
                d.wallCost = 900; d.boxWeight = .9f; d.zombiesDamageMul = 5; d.zombiesReserve = 60; d.forgeName = "Six Feet Under"; d.forgeMagMul = 2;
            } },
            new() { id = "gl6", eyeRelief = 0.17f, sprintShift = new Vector3(0, .038f, 0), sprintEuler = new Vector3(-3, -41, 8), set = d =>
            {
                d.displayName = "GL-6"; d.weaponClass = WeaponClass.Launcher; d.fireMode = FireMode.Semi; d.rpm = 130; d.magSize = 6; d.reserveAmmo = 12; d.inMultiplayer = false;
                d.damageByRange = Falloff(0, 60); d.headMul = 1; d.penetrationCm = 0; d.maxPierce = 0; d.projectileSpeed = 46; d.blastRadius = 4.6f; d.blastDamage = 135;
                d.adsInTime = 0.28f; d.adsOutTime = 0.2f; d.sprintOutTime = 0.24f; d.drawTime = 0.55f; d.holsterTime = 0.3f; d.shellReload = true; d.shellStartTime = .55f; d.shellLoopTime = .5f; d.shellEndTime = .45f; d.reloadTime = 4; d.reloadEmptyTime = 4; d.moveScale = 0.9f; d.adsMoveScale = 0.6f;
                d.hipSpread = 1.4f; d.hipSpreadMax = 3; d.spreadPerShot = .6f; d.recoilPattern = new[] { V(.2f, 2), V(-.3f, 2), V(.3f, 2) }; d.recoilNoise = V(.2f, .2f); d.recoilRecovery = 11; d.gunKick = new Vector3(.06f, 3.5f, 2); d.cameraShake = .5f; d.adsZoom = 1.2f;
                d.muzzleFx = "muzzle/launcher"; d.shellFx = ""; d.tracerFx = ""; d.loudness = 55; d.botRange = V(10, 35); d.botBurst = new Vector2Int(1, 2);
                d.boxWeight = .5f; d.zombiesDamageMul = 9; d.zombiesReserve = 30; d.forgeName = "Half Dozen of the Other"; d.forgeMagMul = 2;
            } },
            new() { id = "inferno", eyeRelief = 0.3f, set = d =>
            {
                d.displayName = "Inferno"; d.weaponClass = WeaponClass.Special; d.fireMode = FireMode.Stream; d.rpm = 600; d.magSize = 100; d.reserveAmmo = 200; d.inMultiplayer = false;
                d.damageByRange = Falloff(0, 14, 6, 14, 9.5f, 7); d.headMul = 1; d.neckMul = 1; d.armMul = 1; d.legMul = 1; d.penetrationCm = 0; d.maxPierce = 6; d.maxRange = 9.5f;
                d.adsInTime = 0.24f; d.adsOutTime = 0.18f; d.sprintOutTime = 0.2f; d.drawTime = 0.5f; d.holsterTime = 0.28f; d.reloadTime = 2.4f; d.reloadEmptyTime = 2.4f; d.moveScale = 0.92f; d.adsMoveScale = 0.75f;
                d.hipSpread = 5; d.hipSpreadMax = 6; d.spreadPerShot = 0; d.recoilPattern = new[] { V(0, .03f), V(.02f, .03f), V(-.02f, .03f) }; d.recoilNoise = V(.03f, .03f); d.gunKick = new Vector3(.004f, .1f, .1f); d.cameraShake = .08f; d.adsZoom = 1.05f;
                d.muzzleFx = "weapon/flame"; d.shellFx = ""; d.tracerFx = ""; d.loudness = 35; d.botRange = V(0, 8); d.botBurst = new Vector2Int(10, 30);
                d.boxWeight = .5f; d.zombiesDamageMul = 6; d.zombiesReserve = 300; d.forgeName = "Slow Roast"; d.forgeMagMul = 1.5f;
            } },
            new() { id = "arc", eyeRelief = 0.28f, sprintShift = new Vector3(0, -.03f, -.04f), sprintEuler = new Vector3(-22, -14, 6), set = d =>
            {
                d.displayName = "ARC-9"; d.weaponClass = WeaponClass.Special; d.isSecondary = true; d.fireMode = FireMode.Semi; d.rpm = 150; d.magSize = 12; d.reserveAmmo = 96; d.inMultiplayer = false;
                d.damageByRange = Falloff(0, 110, 30, 110, 45, 80); d.headMul = 1; d.neckMul = 1; d.armMul = 1; d.legMul = 1; d.penetrationCm = 0; d.maxPierce = 0; d.maxRange = 45;
                d.adsInTime = 0.15f; d.adsOutTime = 0.12f; d.sprintOutTime = 0.12f; d.drawTime = 0.32f; d.holsterTime = 0.2f; d.reloadTime = 1.7f; d.reloadEmptyTime = 2; d.moveScale = 1; d.adsMoveScale = 0.85f;
                d.hipSpread = 1.2f; d.hipSpreadMax = 2.5f; d.spreadPerShot = .3f; d.recoilPattern = new[] { V(.1f, 1.3f), V(-.2f, 1.3f) }; d.recoilRecovery = 15; d.gunKick = new Vector3(.04f, 3, 1.5f); d.cameraShake = .35f; d.adsZoom = 1.15f;
                d.muzzleFx = "muzzle/arc"; d.tracerFx = "tracer/arc"; d.shellFx = ""; d.loudness = 60; d.botRange = V(2, 25); d.botBurst = new Vector2Int(1, 2);
                d.boxWeight = .22f; d.zombiesDamageMul = 24; d.zombiesReserve = 96; d.forgeName = "Ohm Wrecker"; d.forgeDamageMul = 2.5f; d.forgeMagMul = 2;
            } },
            new() { id = "knife", eyeRelief = 0.3f, sprintShift = new Vector3(0, -.03f, -.02f), sprintEuler = new Vector3(-8, -10, 4), set = d =>
            {
                d.displayName = "Knife"; d.weaponClass = WeaponClass.Melee; d.isSecondary = true; d.fireMode = FireMode.Semi; d.rpm = 105; d.magSize = 1; d.reserveAmmo = 0; d.inCrate = false;
                d.damageByRange = Falloff(0, 135); d.headMul = d.neckMul = d.armMul = d.legMul = 1; d.penetrationCm = 0; d.maxPierce = 0; d.maxRange = 2.1f;
                d.adsInTime = 0.15f; d.adsOutTime = 0.12f; d.sprintOutTime = 0.05f; d.drawTime = 0.25f; d.holsterTime = 0.16f; d.moveScale = 1.06f; d.adsMoveScale = 1;
                d.hipSpread = 0; d.hipSpreadMax = 0; d.spreadPerShot = 0; d.moveSpreadAdd = 0; d.airSpreadAdd = 0; d.recoilPattern = new[] { V(0, 0) }; d.recoilNoise = V(0, 0); d.gunKick = Vector3.zero; d.cameraShake = .1f; d.adsZoom = 1;
                d.muzzleFx = d.shellFx = d.tracerFx = ""; d.loudness = 4; d.botRange = V(0, 3); d.botBurst = new Vector2Int(1, 1); d.zombiesDamageMul = 1.15f; d.forgeName = "Last Word"; d.forgeDamageMul = 6; d.forgeMagMul = 1;
            } },
        };

        public static readonly string[] Grenades = { "frag", "sticky", "flash", "smoke" };

        /// <summary>Grenades are weapons too, so kills with them have a name and an icon. The throwing hand is shared.</summary>
        static WeaponDef Grenade(WeaponDef d, string id)
        {
            d.id = d.audioId = id; d.displayName = id switch { "frag" => "Frag", "sticky" => "Sticky Charge", "flash" => "Flashbang", _ => "Smoke" }; d.weaponClass = WeaponClass.Special; d.fireMode = FireMode.Semi; d.inMultiplayer = d.inCrate = false; d.magSize = 1; d.reserveAmmo = 0; d.damageByRange = Falloff(0, 0);
            (d.blastRadius, d.blastDamage) = id switch { "frag" => (6.5f, 160), "sticky" => (5.2f, 175), "flash" => (9f, 0), _ => (5f, 0f) }; d.projectileSpeed = 17; d.drawTime = .25f; d.holsterTime = .15f; d.muzzleFx = d.tracerFx = d.shellFx = ""; d.loudness = id == "smoke" ? 20 : 80; d.wallCost = id == "frag" ? 250 : 0; d.zombiesDamageMul = 4; d.forgeName = ""; d.hapticKick = d.hapticTail = 0;
            d.viewmodelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.VmPath("throw")); d.worldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.GrenadePath(id)); d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(WeaponIcons.PathOf(id)); return d;
        }

        static WeaponDef Def(string id)
        {
            var path = $"{Defs}/W_{id}.asset"; var d = AssetDatabase.LoadAssetAtPath<WeaponDef>(path);
            if (!d) { d = ScriptableObject.CreateInstance<WeaponDef>(); AssetDatabase.CreateAsset(d, path); }
            return d;
        }

        public static IEnumerable<string> Ids => Table.Select(t => t.id);

        static Dictionary<string, Tune> _byId;
        public static Tune Of(string id)
        {
            _byId ??= Table.ToDictionary(t => t.id); if (!_byId.TryGetValue(id, out var t)) t = new Tune { id = id, set = _ => { } };
            if (!t.def) { t.def = ScriptableObject.CreateInstance<WeaponDef>(); t.def.id = id; t.set(t.def); foreach (var h in Hand) if (h.id == id) (t.def.triggerWeight, t.def.triggerReset, t.def.hapticKick, t.def.hapticTail) = (h.weight, h.reset, h.kick, h.tail); }
            return t;
        }

        [MenuItem("Hardscope/Weapons/Write Data")]
        public static void Write()
        {
            Directory.CreateDirectory(Defs); Directory.CreateDirectory(Path.GetDirectoryName(Catalog)); var list = new List<WeaponDef>();
            foreach (var t in Table)
            {
                var d = Def(t.id);
                EditorUtility.CopySerialized(Of(t.id).def, d); d.name = "W_" + t.id; d.audioId = t.id;
                d.viewmodelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.VmPath(t.id)); d.worldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabs.WorldPath(t.id)); d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(WeaponIcons.PathOf(t.id));
                var rig = d.viewmodelPrefab ? d.viewmodelPrefab.GetComponent<ViewmodelRig>() : null;
                if (rig) foreach (var a in new[] { VmAction.Reload, VmAction.ReloadEmpty }) if (rig.TryGet(a, out var c)) foreach (var m in c.moments) if (m.name == "magin") d.reloadCommit = Mathf.Max(a == VmAction.Reload ? 0 : d.reloadCommit, Mathf.Min(.95f, m.time / c.clip.length + .02f));
                EditorUtility.SetDirty(d); list.Add(d);
            }
            var cat = AssetDatabase.LoadAssetAtPath<WeaponCatalog>(Catalog); if (!cat) { cat = ScriptableObject.CreateInstance<WeaponCatalog>(); AssetDatabase.CreateAsset(cat, Catalog); }
            cat.weapons = list.ToArray(); cat.grenades = Grenades.Select(id => { var d = Grenade(Def(id), id); EditorUtility.SetDirty(d); return d; }).ToArray(); EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); File.WriteAllText(HandTablePath, HandTable()); Debug.Log($"[HS] weapon data: {list.Count} weapons");
        }

        /// <summary>How big a shot looks, 0-1: first-shot climb, the gun's own kick and flip, and the camera jolt, each against the biggest in the armoury.</summary>
        public static float Picture(WeaponDef d) => (d.recoilPattern[0].y / 4.6f + d.gunKick.x / .1f + d.gunKick.y / 7f + d.cameraShake) / 4f;

        /// <summary>docs/HAPTICS_WEAPONS.md, from the numbers above.</summary>
        public static string HandTable()
        {
            string F(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); var b = new System.Text.StringBuilder();
            b.Append("# Guns in the hand\n\nWritten by `Hardscope/Weapons/Write Data` from `WeaponTuning.Hand`. Edit there, not here.\n\n- **Weight**: times the player's own firmness (1 = normal). Above 1.2 only where 0.3 s or more passes between shots.\n- **Reset**: how far to ease off before the next shot, as a share of the press point. Higher is shorter. Heavy automatics have a deep reset, so holding fire is easy.\n- **Kick**: 0-1. **Tail**: seconds it rings on. On automatics it ends before the next shot; where a Forge tail would not, the haptics engine cuts it.\n- **Picture**: how big the shot looks, 0-1, from `recoilPattern[0]`, `gunKick` and `cameraShake`. Kick follows it.\n- **Forge** guns (`gun.Feel(true)`): weight +5 % within the same limits, kick up to a third more (less the closer it is to 1), tail +25 %.\n\n| Gun | Weight | Reset | Kick | Tail | Picture | Forge weight / kick / tail | Why |\n|---|---|---|---|---|---|---|---|\n");
            foreach (var h in Hand) { var d = Of(h.id).def; var f = d.Feel(true); b.Append($"| {d.displayName} | {F(h.weight)} | {F(h.reset)} | {F(h.kick)} | {F(h.tail)} | {F(Picture(d))} | {F(f.Weight)} / {F(f.Kick)} / {F(f.Tail)} | {h.why} |\n"); }
            return b.ToString();
        }
    }
}
