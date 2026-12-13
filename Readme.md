# Crimson Tactics

**Developer:** Prakhar Bhatnagar
**Unity Version:** 6000.3.7f1
**Architecture:** 3D isometric turn-based squad skirmish

A complete isometric tactical battle. Two squads deploy on a 10x10 board, trade moves and
attacks across a mix of melee and ranged archetypes, and fight until one side is wiped out.
Everything is driven by a custom A* grid, mathematical raycast picking, procedural
presentation and a runtime-built HUD - no NavMesh, no tile colliders, no hand-placed UI.

---

## Visual Preview

![Gameplay Preview](Assets/Documentation/Gameplay.gif)

---

## How to Play

Open `Assets/Scenes/Main.unity` and press **Play**.

**Goal:** destroy every enemy unit before your squad is wiped out.

**Controls**

| Input | Action |
| --- | --- |
| Left click a friendly unit | Select it and preview its options |
| Left click a blue tile | Move there (uses the unit's move for the round) |
| Left click a red enemy | Attack it (uses the unit's attack for the round) |
| Left click another friendly unit | Switch selection at any time |
| `Space` / `Enter`, or **End Turn** | End the player phase and let the enemy act |
| **Battle Again** | Restart the battle after victory or defeat |

Each unit may move **once** and attack **once** per round, in either order. A unit that has
spent both actions is dimmed out of the selection rotation, and the phase ends automatically
once every unit has acted.

**Reading the board**

* **Blue tiles** are legal destinations for the selected unit.
* **Red tiles** mark enemies that are currently inside its attack range.
* **Cyan** marks the selected unit; **gold** is the cursor hover.
* Health pips float above every unit - one pip per remaining hit point.

---

## Roster

| Unit | Side | HP | DMG | MOVE | RANGE | Role |
| --- | --- | --- | --- | --- | --- | --- |
| Vanguard | Player | 12 | 3 | 3 | 1 | Front line bruiser |
| Ranger | Player | 7 | 2 | 4 | 2 | Mobile ranged damage |
| Raider | Enemy | 5 | 2 | 4 | 1 | Fast flanker |
| Brute | Enemy | 8 | 3 | 2 | 1 | Heavy hitter, slow |
| Skirmisher | Enemy | 4 | 1 | 4 | 2 | Fragile ranged pest |

All numbers live in `UnitStats.For()` inside `Assets/Scripts/UnitData.cs`, so the entire
roster can be rebalanced from one table.

The opening deployment for `Crimson Crossing` is two player units against three enemies,
with blocked tiles forming cover through the middle of the board.

---

## Core Architecture

**Grid and picking** - `GridManager` is the composition root. In `Awake` it generates the
board from the level asset, scatters obstacles, frames the orthographic camera, scales the
plinth and the light intensity, then hides the template tile. Picking is pure maths: a
`Plane` at the tile surface plus `Camera.ScreenPointToRay`, with
`Mathf.FloorToInt(position + 0.5f)` mapping the hit point to grid coordinates. Tiles have no
colliders at all. Clicks that land on the HUD are rejected through
`EventSystem.IsPointerOverGameObject()`.

**Occupancy and pathfinding** - every `Tile` exposes `occupant`; `Unit.PlaceOnGrid` and
`Unit.ReleaseTile` maintain it as units hop around. A* (`Pathfinding`) uses an integral
Manhattan heuristic, a reusable neighbour buffer and a single reset pass, and only expands
tiles that `CanEnter` allows. `Pathfinding.ReachableTiles` runs the same rules as a BFS to
paint the movement overlay and to validate a destination.

**Units** - `Unit` is the shared actor: stats, grid position, hop movement with a sine arc,
lunge attacks, damage, death animation, health pips and combat audio. `PlayerMovement` is a
one-line subclass used as the player-side prototype; `EnemyAI` adds an `AIInterface` policy
that scores targets (in range > closest > most wounded), prefers a tile from which it can
strike this round, otherwise closes the distance and attacks if the move connects.

**Battle director** - `TurnManager` owns all sequencing and knows nothing about concrete
brains beyond `AIInterface`. It deploys both sides from the level asset (cloning the scene
prototypes for extra units), validates every click against the selected unit, runs player
actions as coroutines, drives the enemy phase unit by unit, and watches `OnDamaged` /
`OnDied` to decide victory or defeat.

**Presentation** - `BattleHUD` builds its canvas, panels, buttons and floating damage numbers
in code at runtime. `Sfx` synthesises every sound effect as an `AudioClip` procedurally, so
the project ships without audio or sprite imports.

---

## Authoring Levels

Select `Assets/ObstacleData.asset` and use **Tools > Obstacle Editor**.

* **Obstacle / Player / Enemy / Erase** tools paint straight into the asset; clicking a cell
  that already holds the current tool removes it.
* Pick an archetype before placing a unit to choose its stats.
* The window flags entries outside the board and tiles holding two things at once, and
  **Clean Up Data** resolves both.
* Grid width and height can be changed freely; shrinking the board prunes the coordinates
  that fall off it, and the camera, plinth and lighting re-fit automatically at play time.

The same asset is read at runtime by `GridManager` (board + obstacles) and `TurnManager`
(deployment), so a new level needs no scene edits.

![Obstacle Editor Tool](Assets/Documentation/ObstacleTool.png)

---

## Engineering Notes

* **No NavMesh, no tile colliders:** movement is grid maths end to end, which keeps the
  board cheap and fully deterministic.
* **Scene-safe refactor:** class and serialized field names were preserved so the existing
  scene references (`player`, `enemy`, `tile`, `obstacle`, `dataObstacle`) keep resolving.
* **Runtime visuals:** health pips, HUD, damage popups and every sound effect are generated
  at runtime, so the project carries no presentation assets.
* **Dynamic framing:** non-square boards still get correct camera bounds, plinth scaling and
  light flux.
