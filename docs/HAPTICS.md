# Haptics: what the pad's motor can do, and how the game uses it
*Commits named here are those of the private history in which the game was made. A published history may begin later; the dates still tell the order.*


Code: `Assets/Game/Haptics/Engine` (what is felt), `Tools/native/haptics` (the scheduler and the motor thread; `build.sh` builds and tests the bundle).
Contract for everyone else: `Haptics.Play / Shake / Hold` in `Assets/Game/Core/Haptics.cs`.

## Approved baseline: commit `2a3f981`
23 December 2026, the owner with a hand on the pad: **"that was awesome! its perfect! for now at least"**.
They felt P9, MX-9, KR-74, HMG-60, R-357, Longbow and Double Deuce, then getting shot, heartbeat, explosion and the big blast (285 pulses, none refused), played by a script, not in a match.
- These patterns and the twelve pieces they are made of are kept in `Assets/Game/Haptics/Tests/Approved`. The tests `Approved...` fail when one of them changes. Replace the stored copy only after the owner has felt and liked the new one.
- The other guns and moments were not played for them. They are made from the same pieces and should stay in the same family.
- First time in the game itself, with sound, the guns' own triggers and the silenced click: 23 December 2026, 02:15, build eeddb1d2, training range, 5.5 minutes, 1451 pulses, none failed. "Pretty awesome!!!" One wish: raising a scope felt "like a light double vibrate". It was two ticks 32 ms apart; now it is one.
- `Tools/native/haptics/pad_show.py` plays the approved set again with spoken names, for a video.

## The motor (macOS 27.3, MacBook Pro 16" M3 Pro, "ActuatorRevision" 11)

### Read in Apple's code (disassembly of MultitouchSupport) and confirmed in software
The framework ran for real with the driver calls caught by `hh_dry.c`; the bytes below are what it wanted to send.
- `MTActuatorActuate(actuator, id, flags, amplitude, length)`: the two "undocumented" floats are **multipliers for strength (0-2) and length**. Flags 1, 2, 4 choose the factors for the light, medium and firm click of System Settings, 8 the silent variant. 0 for the strength means 1 for the push but switches the tones off: that is what the game did before.
- The six clicks are not recordings. Each is **composed on the Mac** from a table inside the framework: one push (Gaussian, strength 14-70, 4-8 ms) and up to five tones (sine, square or sawtooth, own strength, start, length and pitch). The result, 3 + 5 x tones bytes, goes to the driver as report 0x53: "play this now". Nothing is stored in the pad.
- `MTActuationCreateFromDictionary` + `MTActuationActuate` do the same for **our own** push and tones. This is what the engine uses.
- Limits of the format: time in steps of 1/24 ms, tone start and length up to 10.6 ms each, so one waveform lasts at most about 21 ms. Lowest pitch 94 Hz. A push asked for below 14 is played at 14, about a quarter of a full click here: anything fainter has to be tones alone.
- The table differs per motor generation (15 of them). On this Mac a full click is a push of 50 (65 on "firm"), a faint one 20; the strongest tone Apple plays is 0.32 at 100 Hz.

What we call: create, open, play, close. `MTActuatorOpen` itself also asks the driver for "host click control", as it does for every program that opens the motor; the request belongs to our connection, which we close when the game is not in front (that this leaves nothing behind follows from reading Apple's code, it was not measured). Never called by us: `SetFirmwareClicks`, `SetReport`, click-control hand-off, system-wide switches, any preference.

### Measured on this pad (22-23 December 2026, Mac left alone)
| | |
|---|---|
| 209 test waveforms and 261 of the real gun patterns | all accepted, return code 0 |
| One call | 3.6 ms on average; 4.7 ms at worst in the first run, 14.4 ms once in the second. It blocks, so it must never be on the game's thread |
| Our timing (thread wake-up) | at most 0.08 ms late, on a Mac busy with other work |
| Shortest spacing tried | 9 ms, 20 in a row, all accepted |
| A stronger waveform sent 4, 8 and 12 ms after the start of an 18.5 ms one | 15 of 15 accepted, the call takes 3.6 ms as always: the driver neither refuses nor makes us wait |

### Not known
- Whether the pad really *moved* for each single one. The owner heard and felt the patterns, so they do arrive; a return code only says "accepted". The microphone was off limits.
- What the pad then makes of two overlapping waveforms (cuts the first off, adds them up, drops one). The driver does not say. The scheduler avoids the overlap, except when something stronger cuts in: a blast, or the next pull of a single-shot trigger into the ring of the last shot.
- How long the pad quivers afterwards. `Shaking()` assumes 12 ms.
- Whether pads older than Apple silicon take our waveforms. If not, we fall back.

## From the game to the hand
1. `HapticsEngine.Play` turns a moment into a short sequence out of twelve pieces (Tick, Click, Latch, Snap, Crack, Punch, Thump, Ring, Low, Rough, Buzz, Soft).
2. `Shake` and `Hold` of all lanes are woven into **one** texture: the strongest lane sets the grain, the others add a little. Laid out only 60 ms ahead.
3. The scheduler (`hh_core.c`) decides which pulses are played. A real-time thread plays them, so rhythm does not depend on the frame rate.

**Who wins.** 6 close blast, death / 5 own shot, melee hit, heavy hit taken / 4 kill, headshot, hit taken, second blow / 3 clicks, hit marks / 2 rings and small things / 1 shakes and rumbles. A stronger pulse keeps 4 ms before and 20 ms after itself clear of other sequences (its own ring may follow at once), so shots stay readable while the ground shakes. Kills and hits taken do not get lost under a shot: they step behind it (at most 120 ms).

**Guns.** `hapticKick` sets the strength, `hapticTail` how long the ring lasts, the weapon class which piece hits: pistol and SMG Snap, rifle Crack, LMG and sniper Punch, shotgun Thump and then a shove, launcher soft and then low, the .50 hits twice. In automatic fire the first round stands out, the next start lower and climb over about ten rounds; the ring only fills the time between two rounds. Above 860 rounds a minute it alternates strong and light. The trigger's weight chooses the click of the trigger break: crisp, normal, or a double one for heavy pulls.

**Out of the Forge.** Kick, tail and weight are read here as `gun.Feel(HudState.Upgraded)`, and that is the only place where a shot gets stronger: whoever calls `Haptics.Play` for a shot asks for the same strength, forged or not. (The player module makes bolt, magazine and dry fire of a Forge gun a quarter harder; the engine adds nothing to those.) The trackpad's trigger uses the same weight. If the gun changes while a finger holds on, the press keeps its points until the finger is where the new gun would have it too, so a swap never fires and never lets go (`ForceTrigger.HandOver`). Checks: `GunInHandTests`, `KickTests`, `ForceTriggerTests`, and `u.py play ForgePlay` for the whole chain.

**Settings.** `trackpadHaptics` scales everything, `trackpadRumble` also scales Shake and Hold, `trackpadClick` only the trigger break.

**Caps.** Load (strength x time, over about a second) fades the texture from 0.20 and stops everything at 0.45. 60 rounds from an LMG inside a permanent blast stay below that and every round is still played.

![Every weapon](haptics_guns.png)

## Silence
Another app in front, a menu (the menu's own ticks stay), the mouse in use, sleep, user switching, quit: silent at once, at most one running waveform (20 ms) is finished. If the game hangs, silence 150 ms after the last frame. The driver connection is closed while the game is not in front. Unattended runs (batch mode, scenarios) never move the pad: they write a tape, `HapticsDriver.Tape`.

## Falling back
Own waveforms -> Apple's six clicks with our strength -> `NSHapticFeedbackManager` -> nothing. `Haptics.Current.Available` is true only for the first two; the click guard must not silence the Mac's click otherwise. A dead handle (sleep) is reopened once, then every 2 s. Pads that come and go are noticed through IOKit; the pad under the hand (`ITrackpad.DeviceId`) is the one that is driven, else the built-in one. External pads and sleep were not tested on hardware.

## What has been checked, and how
| | |
|---|---|
| On the pad, felt by the owner | the approved set above |
| On the pad, driver answers only | 470 waveforms, spacing, cutting in, timing |
| Real framework, driver calls caught (`build.sh`) | the bytes sent, timing, hang, stop, restart, a dead handle, a system without own waveforms, a driver that always fails, Intel code under Rosetta |
| Scheduler alone, or engine on a tape | rhythm at 30-144 fps, ranks, caps, silence, settings, every gun of the armoury plain and forged, no garbage per frame, the approved patterns |
| In the running game (`HapticsPlay`) | installs itself, rhythm, menu, pad not in use; in the editor and in a built app |
| Not tested | sleep and wake, external Magic Trackpads coming and going, other Macs, older macOS |

Known and left alone: the game fires in whole frames, so the beat of automatic fire wanders by up to one frame (8 ms at 120 fps, 17 ms at 60), exactly as its sound does.

## Trying things
- `Tools/native/haptics/build.sh` builds the universal bundle, tests the scheduler, then the whole path with the hardware cut out. `HH_REC=file` records the bytes, `HH_FAIL_AT=n` makes the nth call fail.
- `build.sh --live <lock file> [seconds]` runs on the real pad once nobody has touched the Mac for 30 s.
- `python3 -I Tools/u.py test EditMode --filter HapticsTests`, then `draw.py` draws guns, moments and shakes from the tapes. `live_tape.py <lock>` plays the drawn guns on the real pad, under the same rules as `--live`.
- `python3 -I Tools/u.py play HapticsPlay out` checks the engine inside the running game, on the tape.
- Every scripted run (`u.py play`, or a built app with `-scenario`) leaves `haptics.csv` in its output folder: what the pad would have been told to do. `draw.py run <that file>` makes a timeline and says how busy the hand was.
