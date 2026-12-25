# What would this have cost through the API?

`cost.py` answers that for any project you work on with Claude Code. It reads the records Claude Code keeps on your Mac, adds up the tokens and multiplies them with Anthropic's list prices.

## Setup
None. It needs Python 3.9 or later, which comes with Apple's command line tools (`xcode-select --install`), and no packages. To use it elsewhere, copy the one file `cost.py`.

## Usage
The live view opens with a double click: `Overview site.command` at the top of the project, then type 5. In Terminal, in the folder of this project:

| | |
|---|---|
| `python3 -I Tools/cost/cost.py` | this project, all sessions so far: the sum, by kind of token, the last hour, the ten dearest agents, by hour |
| `python3 -I Tools/cost/cost.py --watch` | the same as a live view, new every 20 seconds, with who is working right now, dollars an hour and how full each agent's memory is. Ctrl+C ends it |
| `... --project ~/some/folder` | another project |
| `... --session 1a2b` | one session only; the first characters of its id are enough |
| `... --csv costs.csv` | a table with one line per agent, for Numbers or Excel |
| `... --top 30` | a longer list of agents |
| `... --fresh` | count everything again from the start |

The first run reads everything (some seconds for each gigabyte of records); after that only what is new.

## What the numbers mean
**It is not a bill.** Whoever uses Claude Code with a subscription pays the subscription, however large this sum is. It says what the same tokens would have cost at the public prices of the API.

An agent has no memory between two steps. With every step the whole conversation so far is sent again, and a cache makes that cheap:

- **input that was new**: sent for the first time and not kept.
- **cache write**: put into the cache, so that the next step can read it. It costs a little more than plain input.
- **cache read**: the conversation so far, read back from the cache. A twentieth of the price of input (Opus 5.6), but most of all tokens.
- **output**: what the model wrote. Its thinking is part of it.
- **waits over 5 minutes**: the cache of a sub-agent lives five minutes. If a build or a test takes longer, everything has to be written again, at 25 times the price of reading it (Opus 5.6). Cure: look every four minutes, then wait on.
- **without the prompt cache**: every token of every step at the price of new input.
- **memory** (live view): how long an agent's conversation is now. When it is full, the agent has to hand over or start again with a summary. A sub-agent that did not hand over in time stops where it stands; the live view names it for an hour.
- **hours of agents at work**: the time of all agents added up, waiting for programs included, pauses of more than a quarter of an hour left out.

## What it does not know
- **Prices** stand in a table at the top of `cost.py`, with their date. When they change, correct the table. A model that is not in it is listed as unknown and left out of the sum, never guessed.
- Side jobs that Claude Code gives to a small model, such as titles, leave no record here. Claude Code notes its own sum now and then; twice we could compare, and ours was 1.4 and 2.6 % lower.
- Web searches and other extras are not counted.
- Claude Code deletes old records after some weeks (setting `cleanupPeriodDays`). Save a `--csv` of what you want to keep.

It reads `~/.claude/projects` (or `CLAUDE_CONFIG_DIR`): numbers, times and the names of the agents. It changes nothing there and sends nothing anywhere. Where it stopped reading is kept in the folder for caches (`~/Library/Caches/claude-cost`, or `XDG_CACHE_HOME`), never in the project; delete it whenever you like.
