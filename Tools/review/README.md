# The overview site

Films and pictures of the game to watch, to mark and to compare, and the pages around them. It runs on your own Mac: nobody else can see it, and nothing is sent anywhere.

## Start it

Three ways, all do the same:

1. **With the mouse.** Open the project folder in the Finder and double-click **Overview site.command**. The page opens in your browser. A window with a small menu opens too. You may close that window, the site goes on running. (If the Mac asks whether it may end "bash": yes, that is only the menu.)
2. **In the chat with Claude Code.** Type this line, with the `!` and the space in front, and press Return:

       ! python3 -I Tools/review/serve.py --start --open

3. **In the Terminal.** The Terminal has to be in the project folder: type `cd` and a space, drag the folder from the Finder into the window, press Return. Then the same line without the `!`:

       python3 -I Tools/review/serve.py --start --open

The address is always <http://127.0.0.1:8321>. A bookmark is a good idea. Starting it twice does no harm: it only says that it is running already.

## Stop it

Again three ways:

1. **On any page:** click on **Server** at the top right, then on **Stop the server**.
2. **With the mouse:** double-click **Overview site.command** again, type `s` and press Return.
3. **With a line,** in Claude Code (with `! ` in front) or in the Terminal:

       python3 -I Tools/review/serve.py --stop

You need not stop it. It sits there quietly and ends when the Mac is switched off or restarted. After that, start it again.

## Is it running?

Open the address: if the page comes, it is. The dot beside **Server** at the top right is green while it runs. The same as a line:

    python3 -I Tools/review/serve.py --status

`--restart` stops it and starts it again, for example after an update.

## Watch and mark

Click on a picture and it fills the window. Say what you think of it with one key, and it goes on to the next one. Everything is saved the moment you do it.

| Key | What it does |
|---|---|
| `1` `2` `3` | Love it, Fine, Fix it (`0` takes the mark away) |
| `↑` `↓` or Return | the number before, the next one |
| Space | play, stop |
| `←` `→`, or two fingers sideways | picture by picture (with Shift: ten at a time) |
| `S` | full speed, half, a quarter |
| `C` | compare: New, Beside, Slider, Before |
| `B` | the version before, and with every press one further back |
| `N` | write a note |
| click on the picture | a remark on this spot at this moment |
| Esc | back to all pictures |
| `/` | search, among all pictures |
| `?` | all keys at one glance |

**Find something.** At the left of all pictures stand the chapters with how many you have marked. Above them you choose between everything, what you have not marked yet, what is still to fix, and what is new since your last visit. The field on top looks for a word (also in your own notes) or a number; Return opens the first one.

**Sounds** have a chapter of their own. A click on the wave jumps there, and **Remark on this moment** below it writes a remark at the place where it is playing. All other keys are the same.

**New pictures** never push themselves in while you are watching. A line at the bottom left says "5 new pictures"; click on it when you are ready.

**Compare.** When a number has been filmed again, the overview says "Shot again" with your last remark, and `C` shows both versions, side by side or under a slider.

**Light and dark.** The switch is at the top right, beside **Server**. The page remembers your choice.

![All pictures at once, each with its mark and with what you said last time](readme.jpg)

## How is it going?

The page **Now** answers what one asks all day:

- **How is it going?** A few lines from the lead, the agent that directs the others. The newest stands there in large.
- **How do I open the game?** Every finished game in the folder `Build/`, the newest first, each with a button that opens it.
- **What is new?** Everything that has landed, hour by hour. A green line shows from where on a game has it all in it. What touches the secret of the White House says only "Easter egg work" until you ask for more.
- How much room is left on the disk.

The lead writes the lines with

    python3 -I Tools/review/serve.py --now "The new preview is ready. Please try the balcony."

## Share it

The address 127.0.0.1 always means "this Mac", so it works for nobody else, and nothing is ever uploaded by itself. What you can give to a friend is a copy:

1. Click on **Server** at the top right. Under "Save a copy" choose **One file for a mail** or **Folder with films**.
2. When it is ready, click on **Show it in the Finder** and send it like any other file.

| | What is in it | Size |
|---|---|---|
| One file for a mail | the newest picture of every number and the sounds; a film is a still with its length | under 25 MB |
| Folder with films | the same with small films, and once more as a .zip to hand over | about 370 MB each |

Your friend opens the file with a double click (in the folder: `index.html`), in any browser, on a Mac or a PC, without this server. They can search, enlarge and leave marks of their own. Your marks and notes are not in it.

**Their marks, back to you.** What a friend marks stays in their browser until they click on **Send my marks back** and send you the text they get. On your page click on **Add a friend's marks** at the bottom left and paste it. Their marks stand beside yours, with their name, and never change yours.

The same as lines, with more to choose:

    python3 -I Tools/review/serve.py --export                      one file, into Review/exports
    python3 -I Tools/review/serve.py --export --films              the folder and the .zip
    python3 -I Tools/review/serve.py --export guns.html --only G   only the guns
    python3 -I Tools/review/serve.py --export --without Z          all but the undead
    python3 -I Tools/review/serve.py --export --with-marks         with your own marks and notes
    python3 -I Tools/review/serve.py --import-marks text.txt       the marks a friend sent back

## Film something again

With any finished game in `Build/`:

    python3 -I Tools/review/shoot.py G03 A01 F24     these numbers
    python3 -I Tools/review/shoot.py G               a whole reel
    python3 -I Tools/review/shoot.py all             everything, about half an hour

No window opens; the game plays the scenes by itself and the films appear on the page. It takes the newest `HARDSCOPE*.app` in `Build/`, or the one you name with `--app`. The first time it builds a small film tool, which needs the Xcode command line tools.

| Letter | Reel |
|---|---|
| W | the White House |
| G | guns in the hand |
| A | soldiers |
| Z | the undead, hounds, machines, power-ups |
| F | effects: explosions, blood, glass, smoke |
| M | maps |
| H | screens and what stands on them in play |

What every number shows, and how to write a new one: [docs/REVIEW_REEL.md](../../docs/REVIEW_REEL.md).

A sound (letter S) is cut out of any recording. The words of `--moments` stand on the wave:

    python3 -I Tools/review/sound.py S01 mix.m4a "The horde" "Is each warning clear?" --from 14:24 --to 14:48 --moments "0:04 Wailer, 0:08 Burster"

## Where your things are

All of it is in the folder `Review/`, which stays out of git because it is large (almost 4 GB) and personal.

| | |
|---|---|
| `Review/reels/<date>_<version>/` | the films and pictures of one shoot |
| `Review/notes.json` | your marks and notes |
| `Review/notes/` | a picture of every spot you pointed at |
| `Review/perks.json` | what you chose on the page about the perks |
| `Review/friends.json` | marks that friends sent back |
| `Review/now.json` | the lines on the page Now |
| `Review/exports/` | copies to give away; delete them whenever you like |

To keep it, copy the folder. Old shoots may be deleted; the marks stay, only the comparison goes.

## When something is off

- **The page does not come.** The site is not running, for example because the Mac was restarted. Start it (above).
- **"Not saved yet"** or a red ring beside **Server**: the site has stopped. Start it again and leave the page open; it keeps trying and loses nothing.
- **macOS does not want to open Overview site.command.** That happens when the project came as a download. Open System Settings, Privacy & Security, scroll down and choose Open Anyway. Or use one of the lines.
- **"This needs Python 3".** Type `xcode-select --install` in the Terminal. The site needs macOS, any browser and Python 3.9 or newer.
- **"Port 8321 belongs to another program".** Add `--port 8322` to every line, and the address ends in 8322.
- **"No pictures yet".** The folder `Review/` is empty. Film something (above).
- **It does not start.** `Review/server.log` says why.
- **The film tool does not build.** `xcode-select --install`, then try again.

## From a mark to a repair

    python3 -I Tools/review/serve.py --notes         what is to be fixed, with the films and the exact pictures
    python3 -I Tools/review/serve.py --notes all     every mark
    python3 -I Tools/review/serve.py --perks         the choices about the perks

This is how we worked: every "Fix it" became one small task for one agent. The agent read the note, changed the game, filmed the number and looked at the strip before anybody else did (`Tools/review/film sheet film.mp4 strip.jpg 12` puts twelve pictures of a film on one sheet). Then the new film went on the page. What was marked "Love it" had to keep its look.

## The other pages

| Page | What it is | How to make it anew |
|---|---|---|
| [Now](http://127.0.0.1:8321/now) | how it is going, the finished games, what has landed | `Tools/review/now.py` |
| [Perks](http://127.0.0.1:8321/perks) | the machines of the zombies mode: what they really do, names to choose from, new ideas | `Tools/review/perks/` |
| [Session](http://127.0.0.1:8321/session) | the session in numbers and what it would have cost through the API | [Tools/making_of](../making_of/README.md) |
| [Story](http://127.0.0.1:8321/story) | the making of, with pictures | [Tools/making_of](../making_of/README.md) |
| [Guide](http://127.0.0.1:8321/guide) | this text | `Tools/review/README.md` |
| in the terminal | the same numbers live, while agents work | [Tools/cost](../cost/README.md) |

## For another game

The site knows little about this one. Its name stands in one line of `serve.py` (`TITLE, SITE`), the letters and their names in one line of `page.html` (`CHAPTERS`), the colours in `look.css`, the fonts in `Assets/Game/UI/Fonts`. The copies to share are made by `share.py` out of the same `page.html`. The page Now (`now.py`) reads git and the folder `Build/`, and has the list of words that must not give a secret away. The bar (`bar.js`) and the colours come into every page by themselves; a new page is one line in `PAGES` in `serve.py` and a file that begins its body with `<hs-bar></hs-bar>`. Anything that writes these files into `Review/reels/<name>/` can use it:

    F14.mp4  F14_small.mp4  F14.jpg     the film (60 pictures a second), a small one for the overview, a still
    F14.json                            {"number": "F14", "title": "Frag grenade at 5 metres", "look": "Does it hit hard enough?",
                                         "kind": "clip", "file": "F14.mp4", "small": "F14_small.mp4", "poster": "F14.jpg",
                                         "commit": "a8446579", "scene": "Outpost", "shot": "2026-12-23T11:13:23",
                                         "seconds": 4.0, "pictures": 240, "width": 1600, "height": 1034}

A still has `"kind": "still"` and only the two pictures. A sound has `"kind": "sound"`, its file twice (`file` and `small`), a drawn wave as `poster`, and if you like `"moments": [[4, "Wailer"], [8, "Burster"]]`; `sound.py` writes all of it.
