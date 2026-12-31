# How Flickstep was built with AI in JetBrains Rider

A log of the prompts, the problems and the fixes. The code was written by Claude Code (Claude Opus 5.6), an AI agent running in a JetBrains Air session inside Rider 2026.3. I gave the direction, the design brief and the feedback.

![The stage after a zip](docs/smash.jpg)

## The short version

- The agent went from a PDF design brief to a playable level, then to the polished version, by building and testing in Unity from the command line.
- The most useful habit was checking its own work: it played the level with simulated players and looked at screenshots. That caught bugs that passing tests had missed.
- The hardest problem was not code. The art pack's license and the hackathon's rules pulled in opposite directions, and the project had to satisfy both.

## Prompts and what came out of them

| # | What I asked for | What was done |
| --- | --- | --- |
| 1 | "Can you look at this design brief and start working on this game?" Controls top left, time top right, best time under it. | The core loop, a five-section level, three enemy types and the HUD. |
| 2 | Make sure it follows the judging criteria, "just do an initial pass for now". | Design is judged on being "a complete, coherent product experience", so the ghost, finish screen, a one-line hint and sound moved forward from later in the plan. |
| 3 | "is it better to keep it very simplistic or make it slightly more stylized" | Advice, no code: stylize the feedback and the setting, never the things you aim at. |
| 4 | A long voice prompt: a black 1911 with a shooting animation, plain red Synty enemies, hit effects, a longer and better decorated level, name entry and a leaderboard with shots, a bold speedrun UI, Cloud9-like colors, targets closer to the head, and faster zips for hitting the center. | All of it. The level went from 26 enemies to 37 and from five sections to seven. |
| 5 | Commit it, keep the message simple, and make sure the public repo meets the requirements. | A license, a README and an ignore rule for the licensed art, before the first commit. |
| 6 | The full official rules. | Found that the repo must run by itself, which led to the stand-in art described below. |
| 7 | "make them get smashed apart from where the bullet lands so it feels satisfying and fun" | Targets crack outward from the bullet hole and the pieces fly past you. |
| 8 | Pop-up text for shot quality: Perfect, Clean or Hit. | Every landed shot is graded by its distance from the center. |
| 9 | Keep a log of the prompts, challenges and fixes. | This file. |

## Challenges and fixes

### 1. Licensed art in a public repo

**Problem:** The rules say the repo must contain everything needed to run the game. The Synty license says "You must not share the source files of any Assets outside your team."

**Fix:** The Synty folder is ignored by git. Every licensed model sits in an `ArtSlot` next to an original stand-in made of simple shapes. If the pack is missing, the stand-in switches on. The enemy stand-in hangs on the same bones, so it moves the same way.

### 2. Every test passed, and the enemies were invisible

**Problem:** To check a fresh clone, the agent removed the Synty folder and ran the tests. All ten passed. The screenshots showed an empty level: you could shoot the enemies, but you could not see them. The stand-in body parts were attached to the Synty bones, so they were counted as Synty art and hidden with it.

**Fix:** Stand-ins are now left out of that list, and a new test, `EnemiesCanBeSeen`, checks that something is actually drawn where the head is.

**Lesson:** A test that plays the game through colliders cannot tell you what a player sees.

### 3. Is it possible, and how long does it take?

**Problem:** The plan wants first-timers to finish in under two minutes, and there was nobody around to playtest.

**Fix:** `PlaytestBots` are simulated players with a reaction time, flicks that take longer for smaller and further targets (Fitts's law), and aim error that grows with the size of the flick.

| Simulated player | Average time over four runs |
| --- | --- |
| First-timer | 92.7 s |
| Regular | 58.8 s |
| Pro, using the shortcuts | 32.4 s |

These are estimates from a model, not real people, and they cannot say whether the game is fun.

### 4. Players could skip half the level

**Problem:** A check that lists every enemy visible from every landing spot found heads that could be hit from over 100 meters away, far past the intended shortcuts.

**Fix:** Walls between the sections, and enemies stay hidden beyond 75 meters. The same check stops the level from being built if the next head or its target is ever blocked.

### 5. Making accuracy matter

**Problem:** Hitting the edge of a target was as good as hitting the center.

**Fix:** The zip takes 0.12 seconds from the bullseye and up to 0.45 seconds from the edge. The timing, the pop-up word and the colored center of the target all use the same number, so what you see is what you get.

### 6. A smash that starts at the bullet hole

**Problem:** A target cut into the same pieces every time would not look like it broke where you hit it.

**Fix:** `TargetSmash` cuts the disc at the moment of impact, with uneven cracks running from the bullet hole to the rim. Pieces near the bullet fly hardest. A small shader colors each piece by where it sat on the bullseye. On the first try, the finish target's pieces flew away through the wall behind it, so those are now thrown back toward the player.

### 7. Testing while the editor was open

**Problem:** Unity will not open the same project twice, and I had it open.

**Fix:** The agent built and tested in a separate copy, then copied the results back.

## My notes

To be filled in by me, since only I can answer these:

- A change I rejected, and why:
- What playtesters did that surprised me:
- What I tuned by hand after playing:

## Screenshots

| | |
| --- | --- |
| ![Start](docs/start.jpg) | ![Skybridge](docs/skybridge.jpg) |
| ![Main stage](docs/main-stage.jpg) | ![Leaderboard](docs/leaderboard.jpg) |
