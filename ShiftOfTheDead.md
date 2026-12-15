# Shift of the Dead · Solo survival

Open `Assets/Scenes/ShiftOfTheDead.unity` in Unity, press Play, then choose **Start Survival**. The existing Windows executable is an older prototype.

You start with 12 HP at (10, 10), one of the four central tiles in an open 20 × 20 yard. Each wave gives you three seconds to act before the zombies start moving. Walkers, runners and tanks approach from all four edges. The run continues until you die.

| Input | Action |
| --- | --- |
| Arrow keys | Hold to fire in a screen direction. Combine two keys for diagonals. |
| Mouse + Space | Steer with the mouse. Tap Space for a shot or hold for continuous fire. |
| W, A, S, D | Step one tile along the grid per key press. You start with one step per wave. Blocked steps are free. |
| Click a card or press 1, 2 or 3 | Choose a perk and start the next wave. |
| Esc | Pause or resume combat. The pause screen lists current perks. |

Bullets travel across the yard and hit the first infected in their path. Aim ahead of moving targets. When out of ammo, face an adjacent infected and use the same firing controls for a knife swing. It uses the shove damage and cooldown and costs no movement.

## Specialist infected

Each specialist replaces one ordinary spawn. The number of enemies per wave stays the same.

| First wave | Specialist | What to watch for |
| --- | --- | --- |
| 2 | Charger | The orange Charger pauses for 0.65 seconds when within seven tiles, then rushes up to three steps. |
| 3 | Husk | The blue Husk absorbs two points from its first hit. At least one damage gets through. |
| 4 | Screamer | Every six seconds while approaching, the purple Screamer can shorten nearby infected step times by 30% for three seconds. A purple bar marks affected infected. |

## Between waves

Combat waits while you choose one of three distinct random upgrades. Health and position carry over. Each wave refreshes your move, shield and ammo. Your starting supply is 12 rounds and increases by two each wave.

| Perk | Effect per rank |
| --- | --- |
| Heavy impact | +1 direct damage |
| Extra reserves | +5 rounds every wave |
| Barrier | Absorb 2 damage every wave |
| Shockwave | +1 damage to other infected within two tiles of a hit |
| Deep freeze | Add 12% of base enemy step time, up to five ranks |
| Quick feet | One additional WASD step per wave, up to four ranks |
| Brawler | +2 damage to an empty-ammo shove |

Starting a new run clears perks and returns you to the center. The scene references the imported Low Poly Soldiers Demo and Supercyan Character Pack Zombie Sample prefabs and animation clips. ShiftCharacters samples their poses and assigns URP materials to the infected at runtime. The yard uses its own level asset, `Assets/ShiftArena.asset`. The original tactics scene retains its own layout.


The upgrade cards, health gauge and countdown use Bloodlines UI by Alebardium.
