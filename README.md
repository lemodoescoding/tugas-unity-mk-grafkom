# Roll-a-Ball

A simple 3D ball-rolling game made with Unity 6, based on the Unity Learn **Roll-a-Ball** course.

## About

Roll around the play area, collect all 12 pickups, and avoid the enemy.
The enemy starts chasing only after you start moving.

## Controls

| Action | Input |
| --- | --- |
| Move | `W` `A` `S` `D` or arrow keys |
| Jump | `Space` |

## Features

- 12 collectible pickups with a score counter.
- Enemy AI that chases the player using a baked NavMesh.
- Static obstacles and pushable dynamic obstacles.
- Win condition: collect all 12 pickups.
- Lose condition: touch the enemy.

## My Modifications

- **Jump** — the player can jump with `Space` (ground-checked, no double jump).
- **Restart button** — appears after winning or losing and reloads the scene.
- **Enemy waits** — the enemy stays still until the player makes their first move.

## Project Info

- **Unity version:** 6000.7.0f1
- **Main scene:** `Assets/Scenes/MiniGame.unity`
- **Input:** Unity Input System (`Assets/InputSystem_Actions.inputactions`)
- **AI:** AI Navigation package with a baked NavMesh

## How to Run

1. Open the project folder in Unity Hub with Unity 6 (6000.7.0f1).
2. Open `Assets/Scenes/MiniGame.unity`.
3. Press **Play**.

To build: `File > Build Profiles > Windows > Build`.

## Credits

Based on the Unity Learn course **3D Beginner Game: Roll-a-Ball**.
