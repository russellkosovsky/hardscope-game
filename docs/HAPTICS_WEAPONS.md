# Guns in the hand

Written by `Hardscope/Weapons/Write Data` from `WeaponTuning.Hand`. Edit there, not here.

- **Weight**: times the player's own firmness (1 = normal). Above 1.2 only where 0.3 s or more passes between shots.
- **Reset**: how far to ease off before the next shot, as a share of the press point. Higher is shorter. Heavy automatics have a deep reset, so holding fire is easy.
- **Kick**: 0-1. **Tail**: seconds it rings on. On automatics it ends before the next shot; where a Forge tail would not, the haptics engine cuts it.
- **Picture**: how big the shot looks, 0-1, from `recoilPattern[0]`, `gunKick` and `cameraShake`. Kick follows it.
- **Forge** guns (`gun.Feel(true)`): weight +5 % within the same limits, kick up to a third more (less the closer it is to 1), tail +25 %.

| Gun | Weight | Reset | Kick | Tail | Picture | Forge weight / kick / tail | Why |
|---|---|---|---|---|---|---|---|
| Longbow .338 | 0.80 | 0.65 | 0.84 | 0.30 | 0.70 | 0.84 / 0.89 / 0.38 | Match trigger: light, crisp, no surprise in a quickscope. Then a .338 that rolls on through the bolt |
| Warden 98 | 0.75 | 0.68 | 0.72 | 0.22 | 0.56 | 0.79 / 0.79 / 0.28 | Lightest rifle trigger there is, for the fastest scope. Snaps rather than booms |
| Reaper .50 | 1.15 | 0.50 | 1.00 | 0.45 | 0.93 | 1.20 / 1.00 / 0.56 | Service trigger on a .50. The hardest hit, and the longest to fade of anything that burns powder |
| VK-4 Carbine | 1.00 | 0.58 | 0.40 | 0.05 | 0.18 | 1.05 / 0.48 / 0.06 | The yardstick: standard trigger, clean even taps |
| KR-74 | 1.10 | 0.52 | 0.50 | 0.07 | 0.29 | 1.16 / 0.59 / 0.09 | Rougher and heavier than the VK-4, and slow enough to feel every round |
| SMG-45 | 0.92 | 0.63 | 0.36 | 0.05 | 0.17 | 0.97 / 0.44 / 0.06 | Light with a short reset; soft, round .45 pushes |
| MX-9 | 0.85 | 0.69 | 0.26 | 0.03 | 0.14 | 0.89 / 0.33 / 0.04 | Barely a trigger. 950 rounds a minute become a buzz, so each one is small and dry |
| HMG-60 | 1.15 | 0.45 | 0.60 | 0.09 | 0.34 | 1.20 / 0.68 / 0.11 | Heavy to start, easy to hold. The tail nearly fills the gap to the next shot: a deep, steady hammer |
| SPX-12 | 1.30 | 0.48 | 0.90 | 0.20 | 0.72 | 1.37 / 0.93 / 0.25 | Heavy pull, one great shove, then the pump |
| Double Deuce | 1.20 | 0.50 | 1.00 | 0.26 | 0.91 | 1.20 / 1.00 / 0.33 | Two stiff triggers, still quick enough for both barrels. Hits as hard as the .50, over sooner |
| P9 | 1.00 | 0.62 | 0.42 | 0.05 | 0.28 | 1.05 / 0.51 / 0.06 | An ordinary service pistol: tap as fast as you like |
| R-357 | 1.42 | 0.45 | 0.76 | 0.16 | 0.61 | 1.49 / 0.82 / 0.20 | Double action: the trigger also turns the cylinder. Long, heavy, and worth it |
| GL-6 | 1.35 | 0.48 | 0.66 | 0.18 | 0.51 | 1.42 / 0.74 / 0.23 | Stiff launcher trigger, a hollow thump instead of a crack |
| Inferno | 0.95 | 0.40 | 0.12 | 0.08 | 0.04 | 1.00 / 0.16 / 0.10 | A valve, not a trigger: stays open until really let go. Kick and tail are not used: its roar is a held rumble set by the flame (SpecialFire.cs) |
| ARC-9 | 0.88 | 0.70 | 0.62 | 0.55 | 0.37 | 0.92 / 0.70 / 0.69 | An electric switch, no spring behind it. The jolt is medium, the discharge tingles on for half a second |
| Knife | 0.80 | 0.70 | 0.10 | 0.00 | 0.03 | 0.84 / 0.13 / 0.00 | No trigger to fight. Kick and tail are not used: swing and hit are the melee moments of the haptics engine |
