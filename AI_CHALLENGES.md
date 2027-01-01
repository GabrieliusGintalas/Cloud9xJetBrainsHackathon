# How Flickstep was built with AI in JetBrains Rider

A log of the prompts, the problems and the fixes. The code was written by Claude Code (Claude Opus 5.6), an AI agent running in a JetBrains Air session inside Rider 2026.3. I gave the direction, the design brief and the feedback.

![The stage after a zip](docs/smash.jpg)

## The short version

- The agent went from a PDF design brief to a playable level, then to the polished version, by building and testing in Unity from the command line.
- The most useful habit was checking its own work: it played the level with simulated players and looked at screenshots. That caught bugs that passing tests had missed.
- The most useful data came from a real playtest. The ghost recording of my own run showed exactly which half of the level I had skipped.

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
| 10 | After my first playtest: "just model your own kind of models and characters", more blockers, more shortcuts that are "harder to aim", slower movement so you can aim on the way, and a much smaller perfect zone. | 12 original models, a rebuilt zigzag level, five shortcuts, slower zips and a bullseye half the size. |
| 11 | Very subtle screen shake, and a plain white dot for a crosshair. | Shake of under a fifth of a degree that never moves a bullet, and just the dot. |
| 12 | A chart of each run with three accuracy colors, saved with the leaderboard so anyone can compare runs and see the skips others used. | A run chart, and a leaderboard where any run can be laid over yours. |
| 13 | Use the Cloud9 logo, follow the brand guidelines, and do not look endorsed. | The stacked logo on plain boards with clear space, and a notice in the game and README. |
| 14 | After my second playtest: a bigger, more stylized pistol, Unity's humanoid for the enemies, HEADSHOT as its own call-out, red arrows to the next enemy, and level design instead of enemies that appear out of nowhere. | A new pistol, the humanoid, the arrow, and new walls so every enemy can stand there from the start. |
| 15 | Quicker zips, with a plain hit at 1x, clean at 1.25x and perfect at 2x speed. | Exactly those speeds, set in `GameTuning`. |
| 16 | Race anyone's ghost from the leaderboard, and replay the best run while idle, framed like a camera with a red REC. | Both. Every shot is now recorded, so the replay carries out the real run on the real level. |
| 17 | A slightly shorter level with better pathing, and a much brighter target, because far ones blended into the sky. | 24 enemies on the route instead of 34, a path that only moves forward in easier bends, closer shortcuts, and yellow targets. |
| 18 | Targets that never time out, and a dark red HEADSHOT with an explosion that feels better than a basic hit. | Both, with more debris and a deep blast sound. |
| 19 | Drop the comic-style burst behind HEADSHOT but keep the color and text effect, and make targets bright white with a red bullseye instead of yellow. | Both. The white is brighter than the first version and has thinner dark rings, so far targets still stand out. |
| 20 | A softer white, with gray inside, red in the middle and black outlines. | The colors now match the grades: white is HIT, gray is CLEAN and red is PERFECT. |
| 21 | "spam hitting the target instead of being accurate is kind of like the better strategy", so make the bullseye a lot better. | Accuracy now decides how many shots you need. See challenge 14. |
| 22 | "Bullseye should just make it so the target's 1 shot. Everything else should be 2 shot." I rejected the AI's idea that a perfect hit also opens the next target. | Red breaks a target in one shot, gray and white in two. Every enemy needs its own headshot again. |
| 23 | "make the targets 3D instead of just like 2D sprites" | Thick stepped targets with a domed center that sway a little, and solid broken pieces. |
| 24 | "dont make the targets animated or moving side to side" | They appear at once and hold still. A test checks it. |
| 25 | "the target should face the player and not the enemy that was just shot" | The AI had tilted targets to show their thickness, which made them look away from the player. They now face the player exactly, and beveled, shaded edges show the depth instead. |
| 26 | "convert the 3D targets back to 2D. Honestly, the 2D are more clean and easier to recognize and see." | Back to flat rings and flat broken pieces. The cracks on a damaged target now stop before the red center, so the next shot is easy to aim. |
| 27 | "remove the having to hit the target twice if we dont hit the bullseye" | Any hit breaks a target again. Accuracy decides how fast you zip. |
| 28 | "make the leaderboard have a top 100 score", and an animation for the top 10, the top 5 and the highest score before the leaderboard. | A list that scrolls and opens at your own run. The rank rolls down from 100, then slams in blue, silver or gold with confetti and a fanfare. On the first try the confetti was simulated but never drawn, because it had no canvas renderer. A screenshot showed it, and a test now checks that it is drawn. |
| 29 | "make non perfect hits 20% slower for the zipping" | White went from 1x to 0.8x and gray from 1.25x to 1x. Red stays at 2x. |
| 30 | "remove one enemy from each non-shortcut section and then add one more section overall" | 20 enemies on the main route instead of 24, plus the five shortcuts. The new section, Signal Yard, sits between the Relay Towers and the Main Stage. The blockers were worked out again so nobody can skip ahead by accident. |
| 31 | "make all the objects prefabs and clean up the entire unity scene" | 1,114 loose objects became 15 prefabs and one parent, and the scene file went from 3.3 MB to 75 KB. The first rebuild over existing prefabs lost the link to the finish target, because Unity replaces nested objects when it overwrites a prefab. A check that compares links before and after caught it. |
| 32 | "remove all the shortcut sections... Just make everything linear, start to finish, with one target after another", after real playtesters found two things to shoot at confusing. | All five shortcuts are gone, along with their rules, windows and chart marks. The route was laid out again so that shots vary from 11 to 42 meters instead of mostly 14 to 26. From every spot, only the next enemy can be seen. |
| 33 | "keep track of hits and headshots... record all shots, perfect, clean, hit, body hit, and headshot" | All six are saved with each run and shown on the result page and under the chart. Runs saved earlier are counted from their recording. |
| 34 | "is the afk replay working?" | It played correctly, but after a finished run it took over two minutes to start, because each page had its own 60-second wait. It now takes 30 seconds from anywhere. A tiny mouse jitter could also keep it from starting, so that is ignored. |
| 35 | Pasted an error: "The variable finishTarget of RunManager has not been assigned." | The saved link to the finish target broke when the AI rebuilt the prefabs while the scene was open in Unity. The game now finds the finish target itself when it starts, like it already did for enemies. The error was reproduced with the old scene first, and all tests pass with both the old and the new one. |
| 36 | "the progression bar also needs to show body and headshots" | The run chart marks headshots with gold diamonds and body hits with purple squares. On the line itself the target dots covered them, because the two shots are so close together, so headshots moved above the line and body hits below it. |

## Challenges and fixes

### 1. Licensed art in a public repo

**Problem:** The rules say the repo must contain everything needed to run the game. The license of the art pack I started with says not to share its files outside your team.

**First fix:** Keep the pack out of git and switch to simple stand-in shapes when it is missing. That worked, but judges cloning the repo would have seen the worse-looking version.

**Final fix:** Drop the pack. A script, `Tools/build_models.py`, now builds the pistol, the rooftop props and the clouds in Blender. My first playtest of the original enemy showed its arms floating away from its body, so the enemy is now Unity's default humanoid, which may be shared. The repo is complete.

![Some of the models](docs/models.jpg)

### 2. Every test passed, and the enemies were invisible

**Problem:** To check a fresh clone, the agent removed the Synty folder and ran the tests. All ten passed. The screenshots showed an empty level: you could shoot the enemies, but you could not see them. The stand-in body parts were attached to the Synty bones, so they were counted as Synty art and hidden with it.

**Fix:** Stand-ins were left out of that list, and a new test, `EnemiesCanBeSeen`, checks that something is actually drawn where the head is.

**Lesson:** A test that plays the game through colliders cannot tell you what a player sees.

### 3. Is it possible, and how long does it take?

**Problem:** The plan wants first-timers to finish in under two minutes, and there was nobody around to playtest.

**Fix:** `PlaytestBots` are simulated players with a reaction time, flicks that take longer for smaller and further targets (Fitts's law), and aim error that grows with the size of the flick.

| Simulated player | Time |
| --- | --- |
| First-timer | 60 s |
| Regular | 37 s |
| Pro | 22 s |

These are estimates from a model, not real people, and they cannot say whether the game is fun.

### 4. Players could skip half the level

**Problem:** I finished my first real run in 27 seconds, and it felt like taking the shortcuts skipped the whole level. The ghost file had recorded every spot I zipped to. It showed that I hit 13 of the 34 enemies on the main route. From one long shot I could see an enemy 70 meters away, which skipped a whole section by accident. The level check had never caught it, because it only made sure that the *next* enemy was visible.

**Fix:** The route was rebuilt as a zigzag with a blocker at every bend. The level check now also fails the build if anything beyond the next enemy or an intended shortcut can be seen. A small simulator of the sightlines found 20 accidental skips in the first draft of the new level. The final one has none, though some were only closed by hiding far enemies (see 10).

### 5. Making accuracy matter

**Problem:** Hitting the edge of a target was as good as hitting the center.

**Fix:** A bullseye zips twice as fast as an edge hit, with a clean hit in between. This turned out not to be enough (see 14). The timing, the pop-up word and the colored center of the target all use the same number, so what you see is what you get.

### 6. A smash that starts at the bullet hole

**Problem:** A target cut into the same pieces every time would not look like it broke where you hit it.

**Fix:** `TargetSmash` cuts the disc at the moment of impact, with uneven cracks running from the bullet hole to the rim. Pieces near the bullet fly hardest. A small shader colors each piece by where it sat on the bullseye. On the first try, the finish target's pieces flew away through the wall behind it, so those are now thrown back toward the player.

### 7. A chart that passed its test and drew nothing

**Problem:** The test for the leaderboard chart passed: right title, right runs, right summary. The screenshot showed labels around an empty box. The chart class was missing the component that draws it.

**Fix:** Add the component, and make the test check that the chart really produces a drawing.

### 8. Simulated players that ignored the new feature

**Problem:** Zips were slowed down so players could aim on the way, but the simulated players waited until they landed. They reported the pro time as 59 seconds instead of 37, which would have led to the wrong balance changes.

**Fix:** The simulated players now turn toward the next enemy during the zip, like a person would.

### 9. Testing while the editor was open

**Problem:** Unity will not open the same project twice, and I had it open.

**Fix:** The agent built and tested in a separate copy, then copied the results back.

### 10. Hiding a design problem in code

**Problem:** Some enemies further along could be seen through gaps, so the game hid them until you were close. The level check passed, but in play enemies popped in out of nowhere.

**Fix:** The hiding code is gone. Without it, 11 unwanted sightlines showed up. New walls, a gantry and a few moved pieces closed all of them, and the level check no longer cares how far away an enemy is.

### 11. A humanoid that would not lower its arms

**Problem:** All 20 tests passed, and the screenshots showed every enemy in a T-pose. An import setting had dropped the skeleton, so the bones moved and the body did not.

**Fix:** Import it with a skeleton, and test that the body follows its bones and the hands hang down.

### 12. The game thought nobody was playing

**Problem:** A new timer closes a run that has been left alone, for the next person in line. The simulated players never touch a real mouse, so the game kept restarting their runs and the tests never ended.

**Fix:** Shots now count as activity too.

### 13. A path that felt like ping-pong

**Problem:** The zigzag that stopped accidental skips made every hop swing the view by about 90 degrees, and some hops went backward. My recorded run also showed two shortcuts costing 16 seconds and 18 misses, so taking them was slower than not.

**Fix:** The route was redrawn to always move forward, with an average turn of about 50 degrees. A small solver then tried thousands of wall positions and kept the ones that hid the most without covering anything the player needs to see. It got the level to zero accidental skips with 24 blockers. The shortcuts are closer and a little slower.

**What the simulated players caught:** the fourth shortcut landed past the start of the fifth, so nobody could have taken all five. The simulated pro got stuck there, and the last shortcut was moved.

### 14. Spamming beat aiming

**Problem:** After more playtesting I noticed that clicking anywhere on the target was the better strategy. My seven saved runs agreed: a bullseye took 0.14 s longer to aim than an edge hit, and the next headshot came no sooner. A faster zip saves almost nothing, because players aim during the zip anyway.

**What I tried:** Accuracy changed the number of shots, not just the speed. A bullseye breaks the target in one shot. Any other hit only cracks it and knocks it across the head, so it needs a new aim and a second shot. The AI's first version let a perfect hit open the next target too and let gray break it in one. I turned that down for this simpler rule.

| Simulated player, same skill | One shot | Two shots unless it is a bullseye |
| --- | --- | --- |
| Takes aim | 47.7 s | 49.7 s |
| Spams | 40.3 s | 54.1 s |

**Decision:** It worked on paper, but I took it out again after playing with it. Any hit breaks a target in one shot, and accuracy decides the zip speed. The simulation still says that rushing is faster, so this is a choice for flow over balance.

## My notes

To be filled in by me, since only I can answer these:

- A change I rejected, and why:
- What playtesters did that surprised me:
- What I tuned by hand after playing:

## Screenshots

| | |
| --- | --- |
| ![Start](docs/start.jpg) | ![Signal Yard](docs/signal-yard.jpg) |
| ![Storm Gap](docs/storm-gap.jpg) | ![Main stage](docs/main-stage.jpg) |
| ![Comparing runs](docs/compare.jpg) | ![Smash](docs/smash.jpg) |
| ![The best run playing back](docs/replay.jpg) | |
