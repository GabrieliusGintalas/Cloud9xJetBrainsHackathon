# Flickstep

**You go where you flick. Beat the ghost.**

![Smashing a target mid-run](docs/smash.jpg)

Flickstep is a one-level speedrun shooter made for event booths. You cannot walk or jump. Drop an enemy, flick to the bullseye that appears beside their head, smash it, and you zip to where they stood. Every run races a ghost: the best time, or anyone on the leaderboard.

Made for the Cloud9 x JetBrains hackathon, Category 3: Event Mini Game. Flickstep is a fan-made project. It is not owned or endorsed by Cloud9 or JetBrains.

## Why it fits a booth

A booth game has seconds to explain itself and a couple of minutes per player. Flickstep has two inputs, aim and shoot, and the rules are clear from watching one run. The leaderboard and the ghost give the next person in line something to beat.

## Features

- **Aim is movement.** Headshots go off with a bang and bring up the target at once. Body shots take two. The target stays up until you hit it.
- **Accuracy is speed.** Any hit breaks the target, but a red bullseye zips you across twice as fast as gray, and 2.5 times as fast as white. You can line up the next shot on the way.
- **Always one thing to shoot.** One enemy leads to the next, from start to finish, with short flicks and long shots mixed from about 11 to 42 meters.
- **Eight sections** with 20 enemies. Nobody can skip ahead, and a level check enforces it.
- **Race anyone.** Pick a run on the leaderboard and its ghost runs beside you.
- **It draws a crowd by itself.** Leave it alone for 20 seconds and the best run plays back (30 seconds if a run or page was left open), framed like a camera recording. Touch anything to play.
- **Never lost.** A small red arrow points to the next enemy when there is nothing to shoot in view.
- **A chart of every run**: time across, progress up, one dot per target in the color of its grade. Headshots are marked above the line and body hits below it.
- **Every shot is counted**: total shots, headshots, body hits, perfect, clean and hit. They are saved with the run and shown next to the chart.
- **Big moments.** Make the top 10, the top 5 or the best time, and your rank rolls down from 100 and slams into place, with a bigger show for each.
- **A top 100 leaderboard that shows how it was done.** Pick any saved run to lay it over your own and see where it was faster and how accurate it was.
- **Mouse or controller**, including name entry.

![A new high score](docs/celebration.jpg)

![A headshot](docs/headshot.jpg)

![The best run playing back while nobody is at the controls](docs/replay.jpg)

![Comparing a run with one from the leaderboard](docs/compare.jpg)

## Controls

| Action | Mouse and keyboard | Controller |
| --- | --- | --- |
| Look | Mouse | Right stick |
| Shoot | Left click | Right trigger |
| Restart | R | Menu |
| Leaderboard, before a run | Tab | View |
| Race the selected run | Enter | A |

## Run it

1. Install Unity 6000.3.9f1 from Unity Hub.
2. Clone this repo and open the folder as a project.
3. Open `Assets/Scenes/Flickstep.unity` and press Play.

Everything the game needs is in this repo.

## Working on it

- `Assets/GameTuning.asset` holds the settings that affect feel. It can be edited while playing.
- **Flickstep > Rebuild Level** regenerates the level from `Assets/Editor/LevelBuilder.cs`. It overwrites the scene and the prefabs, including changes made by hand.
- The scene is made of prefabs from `Assets/Prefabs`: one per level section in `Level`, put together from the pieces in `Blocks` and `Props`.
- **Flickstep > Validate Level** checks that the next enemy and target are visible from every landing spot, and that nothing further along is, at any distance.
- `Tools/build_models.py` builds every model except the enemy with Blender. It is only needed to change them.
- **Window > General > Test Runner > PlayMode** plays the level from start to finish, including with simulated players of different skill.

## Tools

Built with Unity and JetBrains Rider 2026.3, with Claude Code as the AI agent in JetBrains Air. [AI_CHALLENGES.md](AI_CHALLENGES.md) tells that story: the prompts, the problems and the fixes.

## Credits and license

- Code, sounds and all other models: original, [MIT License](LICENSE). The sounds are generated in code.
- Enemy: Unity's default humanoid, from the Timeline package samples, under the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). See `Assets/Models/Unity`.
- Font: [Barlow Condensed](https://github.com/jpt/barlow), SIL Open Font License, in `Assets/Fonts/OFL.txt`.
- The Cloud9 logo is a trademark of Cloud9, used unmodified under its 2026 logo guidelines. It is not covered by the MIT License.
