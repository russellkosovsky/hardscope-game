# The Mac's own click, and how it comes back

**The rule: a time limit may only bring the click back earlier. It never ends an attempt to bring it back.** An attempt ends when the click reads "on", or when the pad itself has been gone from the system for a minute; then the note stays and the next start looks again.

While you play with the game's own trigger, two clicks compete in your finger: the one macOS plays at its click point, and ours. `Haptics.SystemClick` (`Assets/Game/Haptics/ClickGuard`) turns the first one off while the game is in front and in play.

## The switch
macOS 27.3 serves the trackpad with `HSTouchHIDService`, a plugin that runs inside WindowServer. It has one yes/no, `SystemActuations`. Read in its code:
- it is set to "on" when the plugin starts, and changed only by setting the property of the same name on the pad's HID service, which waits until it is done;
- it is asked each time the plugin is about to play a click, and nowhere else: button events, pressure, touches and force go on;
- reading the property returns that same yes/no. There is no second copy, so "reads on" means that it clicks.

It is private API, **system-wide**, and not tied to our process: that is why everything below exists. It is not one of the owner's settings. We write no preferences, and no preference file on this Mac mentions it.

The system log writes down every click: `log stream --predicate 'subsystem == "com.apple.Multitouch"'` shows "Actuation(id=2) was requested" when a press clicks and "Actuations disabled - Dropping actuation event" when the switch is off.

Older systems serve the pad with `MultitouchHID`, which does not know the property. There the read gives nothing, nothing is silenced, and the feature reports that it is not supported.

Not used, on purpose: `MTDeviceSetSystemForceResponseEnabled` (turns off force handling as a whole, clicks included), firmware clicks, click control hand-over, and pad reports. `NSPressureConfiguration`, the public per-view way, is what the trackpad module already uses: it takes away only the second, deeper click, not the first. Apple's `NSHapticFeedbackManager` goes through the same plugin and is silent too while the switch is off; the game's own connection to the motor does not go through it.

## Who may touch it
`hs_clickhelper`, a small program inside `HARDSCOPE.app/Contents/PlugIns/HSClickGuard.bundle/Contents/Helpers`, is the only one that ever turns the click off. The game starts it and talks to it over a socket. It installs nothing, is no login item, runs in its own session and leaves when the game is gone and the click is back. The game itself can only turn the click **on**, when no helper answers.

At every start, before anything else and also when the setting is off, both turn on a click that is off, whoever did it.

The helper silences only if the game asks (`Want(true)` every frame), the game is in front, our own vibration works, and every pad answers with a plain "on". Before that it writes a note, `trackpad-click-is-off.txt`, into `~/Library/Application Support/Hardscope/HARDSCOPE`. The note goes only after every pad that is there has been read back as "on". No pad, or no answer, proves nothing: the note stays and the attempts go on.

| What happens | What brings the click back |
|---|---|
| Pause, menu, another app in front | the game asks; if nobody renews the wish, 0.25 s later |
| Quit, crash, force quit | the helper notices at once, in two independent ways |
| The game hangs | no word for 2 s |
| Sleep, screen lock, another user, logout, shutdown | the helper: before sleep, otherwise within about 0.1 s |
| Something kills the helper | the game turns the click on itself, then starts a new helper; after the third time it stops asking for silence in this session |
| The helper is stuck | 1 s without an answer to "give it back", 3 s to "silent, please": the game turns the click on itself and does not ask for silence again before the helper has answered |
| macOS does not let the helper run (a downloaded copy, security software) | nothing was silenced; the feature is off for this session, macOS is asked once, and the game never waits for it |
| The switch does not go back | the helper tries for as long as it takes, also after the game has ended; the note stays until it reads "on" |
| The pad is unplugged or switched off while silent | nothing has to: the switch lives in the plugin that serves that pad, and a pad that comes back gets a new one, which starts with "on". The helper waits a minute for it and then leaves; the note stays |
| **Game and helper killed in the same instant** | **the next start of HARDSCOPE**, or a restart of the Mac |
| **Power loss, kernel panic** | **the restart itself** |

How long it takes: normally 5 to 50 ms, and 2 s longer after a hang. There is no upper limit in seconds on a Mac that hardly responds. What holds instead is that as long as one of the two processes lives, it goes on until the switch reads "on".

What to know about the two bold rows:
- After "both killed" the click stays off in all apps until one of those two things happens. If the app is deleted in between, only the restart is left, or the command below from another copy. The helper's command line does not contain the game's name, so that "kill everything called HARDSCOPE" does not hit both.
- Sleep, screen lock, user switch, logout and a pad that is unplugged are written and read, but were not provoked on a real Mac.
- A helper that still owes the click ignores a plain `kill` (SIGTERM); Force Quit or `kill -9` ends it. Normally it owes nothing and leaves within milliseconds. At shutdown macOS sends every process SIGTERM and then SIGKILL (`man 8 shutdown`), so such a helper can use up that waiting time but not stop the shutdown, which brings the click back anyway. It has no window and no dialog and is not an app or a launchd job, so nothing in a logout waits for it. Read, not tried.
- There is never more than one helper waiting for a click to come back, except a second one that itself sees the click off and is trying too.
- That a restart brings the click back is read in the plugin's code (it sets the switch to "on" when it starts, and nothing stores it). Nobody has tried it on purpose.
- If the helper is stuck inside a system call at the moment the game ends, the game has already turned the click on; should that call still switch it off afterwards, the helper sees that the game is gone and turns it on again.

## Getting the click back by hand
Start HARDSCOPE once more, or restart the Mac, or in Terminal:
```
/Applications/HARDSCOPE.app/Contents/PlugIns/HSClickGuard.bundle/Contents/Helpers/hs_clickhelper --restore
```
`--status` shows how it stands. In code: `Haptics.SystemClick.GiveBack()`. In the editor, batch mode and scripted runs the switch is never used.

## Tests
In `Tools/native/clickguard`:
- `build.sh` builds everything, plays through every row above that can be provoked on a stand-in switch (a file), then the hand test in its pretend mode and 100 games that die, hang or lose their helper at random moments, 60 of them on a slow, late and unreliable stand-in. Only then does it put the bundle into the project.
- `guard_test.py <build>/fake random 300`, `minute` and `app`: more random endings, a switch that sticks for over a minute, and the helper inside a real app that macOS started.
- `guard_test.py <build>/real live <log folder>`: the main rows on the real pad, only while nobody uses the Mac. In each case a separate process is armed first that turns the click on after 5 s whatever happens.
- `hand_test.py`: for the owner's finger, spoken, with questions. Only a finger can tell what is felt.
- `HS_CLICK_TRACE=<file>` makes game and helper write down what they do and when.
- `HARDSCOPE.app/Contents/MacOS/HARDSCOPE -batchmode -nographics -clickguardCheck` starts the built game without a window, says in the log whether the helper inside it runs, and quits. Nothing is silenced.

## Results on real hardware
MacBook Pro 16" M3 Pro, macOS 27.3, built-in pad, 23 December 2026, with the helper that ships and a test program in place of the game, nobody at the Mac, load around 40. Three rounds of ten cases, 249 checks, none failed; the click went off and came back 42 times, always by helper or game. The separate dead man's switch never found it off.

| Case | The switch read "on" again after |
|---|---|
| game killed | 10 to 30 ms |
| helper killed (the game turns it on) | 15 to 53 ms |
| both killed: off until the next start, then | 21 to 130 ms |
| game frozen | 1.9 to 2.1 s |
| helper frozen, the game wants the click back | 1.0 s |
| helper frozen, the game plays on | 3.2 to 3.4 s |
| helper frozen, the game ends | 0.4 to 0.6 s |

An earlier build failed one of these checks on the real pad (helper killed): the click had come back and was silenced again by the next helper within some 10 ms, faster than the test could look. That is why the tests now keep a timeline and stop asking for silence.

The owner's finger, the same evening (`hand_test.py`), beside the Mac's own log:

| Step | Felt | Presses, clicks played |
|---|---|---|
| normal | click | 6, 6 |
| switched off | nothing | 5, 0 (all dropped) |
| the game's own four clicks meanwhile | all four | none pressed |
| back, as from the pause menu | click | 1, 1 |
| back after the game was killed | click | 4, 4 |
| back after the game froze | click | 4, 4 |

In the built app (eeddb1d2, batch mode, no window): the helper started from inside the app, read the click as on, and left with the game.

Not tried yet: sleep, screen lock, user switch, restart, a downloaded copy that macOS holds in quarantine, and force frames under a real press while silent.
