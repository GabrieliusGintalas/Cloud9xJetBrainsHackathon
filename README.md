# Flickstep

**You go where you flick. Beat the ghost.**

![Smashing a target mid-run](docs/smash.jpg)

Flickstep is a one-level speedrun shooter made for event booths. You cannot walk or jump. Drop an enemy, flick to the bullseye that appears beside their head, smash it, and you zip to where they stood. Every run races the ghost of the best time.

Made for the Cloud9 x JetBrains hackathon, Category 3: Event Mini Game.

## Why it fits a booth

A booth game has seconds to explain itself and a couple of minutes per player. Flickstep has two inputs, aim and shoot, and the rules are clear from watching one run. The leaderboard and the ghost give the next person in line something to beat.

## Features

- **Aim is movement.** Headshots bring up the target at once. Body shots take two.
- **Accuracy is speed.** A bullseye zips you across almost instantly, and the edge of the target is slower. Every shot is graded PERFECT, CLEAN or HIT.
- **Seven sections** with 37 enemies, from still ones to moving ones, and long-shot shortcuts for confident players.
- **A ghost** of the best run to race against.
- **A leaderboard** with names, times and shots taken, stored on the machine.
- **Mouse or controller**, including name entry.

## Controls

| Action | Mouse and keyboard | Controller |
| --- | --- | --- |
| Look | Mouse | Right stick |
| Shoot | Left click | Right trigger |
| Restart | R | Menu |

## Run it

1. Install Unity 6000.3.9f1 from Unity Hub.
2. Clone this repo and open the folder as a project.
3. Open `Assets/Scenes/Flickstep.unity` and press Play.

The game runs from this repo as it is. Some models come from Synty's POLYGON Military and Generic packs, whose license does not allow sharing the files. Without them, the game shows original stand-in shapes instead. If you own the packs, import them into `Assets/Synty` and the models appear.

## Working on it

- `Assets/GameTuning.asset` holds the settings that affect feel. It can be edited while playing.
- **Flickstep > Rebuild Level** regenerates the level from `Assets/Editor/LevelBuilder.cs`.
- **Flickstep > Validate Level** checks that the next enemy and target are visible from every landing spot.
- **Window > General > Test Runner > PlayMode** plays the level from start to finish, including with simulated players of different skill.

## Tools

Built with Unity and JetBrains Rider 2026.3, with Claude Code as the AI agent in JetBrains Air. [AI_CHALLENGES.md](AI_CHALLENGES.md) tells that story: the prompts, the problems and the fixes.

## Credits and license

- Code and stand-in art: [MIT License](LICENSE).
- Font: [Barlow Condensed](https://github.com/jpt/barlow), SIL Open Font License, in `Assets/Fonts/OFL.txt`.
- Sounds are generated in code.
- Synty models are not included here and are not covered by the MIT License.
