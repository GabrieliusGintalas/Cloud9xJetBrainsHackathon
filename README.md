# Flickstep

You go where you flick. Beat the ghost.

Flickstep is a one-level speedrun shooter made for event booths. You cannot walk or jump. Drop an enemy, flick to the target that appears beside them, shoot it, and you zip to where they stood. Every run races the ghost of the best time.

Made for the Cloud9 x JetBrains hackathon, Category 3: Event Mini Game.

## Controls

| Action | Mouse and keyboard | Controller |
| --- | --- | --- |
| Look | Mouse | Right stick |
| Shoot | Left click | Right trigger |
| Restart | R | Menu |

## Run it

1. Install Unity 6000.3.9f1 and open this folder as a project.
2. Open `Assets/Scenes/Flickstep.unity` and press Play.

## Working on it

- `Assets/GameTuning.asset` holds the settings that affect feel. It can be edited while playing.
- **Flickstep > Rebuild Level** regenerates the level from `Assets/Editor/LevelBuilder.cs`.
- **Flickstep > Validate Level** checks that the next enemy is visible from every landing spot.
- **Window > General > Test Runner > PlayMode** plays the level start to finish.

## Tools

Built with Unity and JetBrains Rider, using Claude Code as an AI agent inside Rider.

## License

The code is under the [MIT License](LICENSE).
