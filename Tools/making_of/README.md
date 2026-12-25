# The making-of: two pages and how to keep them fresh

| | |
|---|---|
| `docs/making-of/session.html` | **The session in numbers**: what was made, by how many and how long, and what the work would have cost through the API. Two sessions beside each other, or one alone |
| `docs/making-of/README.md` | **The story**, with pictures |

Both are pages of the overview site as well (Session and Story), but they need no server.

## Open them
**Double-click `Overview site.command`** at the top of the project, then choose Session or Story in the bar ([how to start and stop the site](../review/README.md)). Or without it:

- **The numbers:** double-click `docs/making-of/session.html`. It is one file and needs no server and no network. Copy it anywhere, send it to anybody.
- **The story:** reads best on GitHub, or in any program that shows Markdown (VS Code: open it and press Cmd+Shift+V).

## Bring the numbers up to date
**On the overview site:** press **Count again** on the page Session. Some seconds later the page is new. It says when it was counted and how long ago that was. The new count lies in `Review/session` and not among the files of the project; the site always shows the newer of the two.

**For good, at the end of a session.** In Terminal, in your own copy of the project ([docs/SWARM.md](../../docs/SWARM.md)), one line counts, writes the page and lands it:

    python3 -I Tools/land.py --sync && python3 -I Tools/making_of/build.py && python3 -I Tools/land.py "The session in numbers, counted at the end"

Without the landing, `python3 -I Tools/making_of/build.py` is enough. It takes 5 to 30 seconds, depending on how busy the Mac is, and needs Python 3.9 or later and git, no packages. With `--look` it also photographs the page with Chrome, light and dark, in three widths, into `.swarm/making_of`: look at them before you commit. With `--out FOLDER` it writes both files somewhere else and touches nothing in the project.

Where the numbers come from:

| Numbers | Source |
|---|---|
| Tokens, dollars, hours of work, long waits, full memories | the records Claude Code keeps under `~/.claude/projects`, read by [`Tools/cost/cost.py`](../cost/README.md). Prices stand at the top of that file |
| Where one session ends and the next begins | a pause of three hours or more in which no agent answered |
| Landings | the reflog of the repository everybody lands in (for a copy: its origin), else the history |
| Lines of code, art, tests, works of other people | the commits of that repository, the last one of each hour |
| Films, pictures and marks | `Review/`, if it is there |
| Free disk space of the second night, when the Mac slept | written down from our logs, in `build.py` |

**When the records are gone.** Claude Code deletes old records after some weeks. That is why every count is kept in `docs/making-of/session.json`: numbers, times and names of tasks, no text of the conversations. From it the page can always be written again, on any computer:

    python3 -I Tools/making_of/build.py --page

So count once more when the work is finished, and land `session.json` together with the page. A new count replaces the old one; it does not add to it. Once the records are gone, use only `--page`.

**What only a person can know** stands at the top of `build.py`:

| | |
|---|---|
| `SESSIONS` | a title and one sentence for each session. A third session appears by itself, with a plain name until you give it one |
| `AREAS` | the parts of the game, a sentence for each, and how the names of its agents begin. The script tells you when it does not know an agent |
| `MOMENTS` | the numbered marks on the time line. Look every time up, and quote nobody |
| `WRONG` | what went wrong, and what it cost |

Texts and charts are in `page.html`. What is hidden in the White House is told nowhere here: keep it so.

## Add a picture to the story
1. Make it small: JPEG, at most 200 KB, in `docs/making-of/pictures`. This joins, cuts, labels and shrinks:

       python3 Tools/making_of/picture.py docs/making-of/pictures/glass.jpg before.png after.png --label "Before" "After"

   (needs Pillow: `pip install pillow`). For a single picture macOS can do it alone: `sips -Z 1600 -s format jpeg -s formatOptions 70 in.png --out out.jpg`.
2. Put it into `docs/making-of/README.md` with a sentence that says what one sees: `![A pane of window glass after three shots](pictures/glass.jpg)`
3. Look at it as a stranger would: no desktop, no names, no folders, nothing that belongs to somebody else.

## Use it for a project of your own
Copy `Tools/cost` and `Tools/making_of` into it, keep the folder names, and create `docs/making-of`. Then in `build.py` write your own `SESSIONS`, `AREAS`, `MOMENTS` and `WRONG`, empty `DISK` (the chart of that night then disappears), and adjust `kind()` (which files are what sort of code) and `ART`. In `page.html` the title, the first paragraph and a few sentences name this game. Everything else works for any project that was built with Claude Code, with or without sub-agents.
