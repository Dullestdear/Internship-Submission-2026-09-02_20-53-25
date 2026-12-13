using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Enemy brain. Unit owns movement, attacks and health; this class only decides what to do:
// strike when a target is in range, otherwise close the distance and strike if the move connects.

public class EnemyAI : Unit, AIInterface
{
    public IEnumerator RunTurn()
    {
        Unit target = PickTarget();
        if (target == null)
        {
            yield break;
        }

        // Already in range: strike without moving
        if (CanAttack && IsWithinAttackRange(target))
        {
            ConsumeAttack();
            yield return AttackRoutine(target);
            yield break;
        }

        if (!CanMove)
        {
            yield break;
        }

        List<Tile> path = PlanPath(target);
        if (path == null)
        {
            yield break;
        }

        ConsumeMove();
        yield return Traverse(path);

        // The move may have brought the target into reach
        if (CanAttack && IsWithinAttackRange(target))
        {
            ConsumeAttack();
            yield return AttackRoutine(target);
        }
    }

    // Prefers a target already in range, then the closest, then the most wounded
    private Unit PickTarget()
    {
        IReadOnlyList<Unit> players = TurnManager.Instance != null ? TurnManager.Instance.PlayerUnits : null;
        if (players == null || players.Count == 0)
        {
            return null;
        }

        Unit best = null;
        int bestScore = int.MaxValue;

        foreach (Unit candidate in players)
        {
            if (candidate == null || !candidate.IsAlive)
            {
                continue;
            }

            int score = (IsWithinAttackRange(candidate) ? 0 : 100)
                        + DistanceTo(candidate) * 2
                        + (candidate.MaxHealth - candidate.Health);

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private List<Tile> PlanPath(Unit target)
    {
        Dictionary<Vector2Int, Tile> tiles = GridManager.Instance != null ? GridManager.Instance.tiles : null;
        if (tiles == null)
        {
            return null;
        }

        // 1) Look for a tile from which the target can be attacked this turn
        List<Tile> best = null;
        foreach (Tile candidate in AttackTiles(target, tiles))
        {
            if (!candidate.IsFree)
            {
                continue;
            }

            List<Tile> path = new Pathfinding(tiles, this).FindPath(currentX, currentZ, candidate.gridX, candidate.gridZ);
            if (path == null || path.Count - 1 > MoveRange)
            {
                continue;
            }

            if (best == null || path.Count < best.Count)
            {
                best = path;
            }
        }

        if (best != null)
        {
            return best;
        }

        // 2) Otherwise step to the reachable tile closest to the target
        Tile fallback = null;
        int bestDistance = int.MaxValue;

        foreach (Tile candidate in Pathfinding.ReachableTiles(tiles, currentX, currentZ, MoveRange, this))
        {
            int distance = Mathf.Abs(candidate.gridX - target.currentX) + Mathf.Abs(candidate.gridZ - target.currentZ);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                fallback = candidate;
            }
        }

        if (fallback == null)
        {
            return null;
        }

        return new Pathfinding(tiles, this).FindPath(currentX, currentZ, fallback.gridX, fallback.gridZ);
    }

    // Diamond of tiles within attack range of the target, excluding the target's own tile
    private IEnumerable<Tile> AttackTiles(Unit target, Dictionary<Vector2Int, Tile> tiles)
    {
        for (int dx = -AttackRange; dx <= AttackRange; dx++)
        {
            int maxDz = AttackRange - Mathf.Abs(dx);
            for (int dz = -maxDz; dz <= maxDz; dz++)
            {
                if (dx == 0 && dz == 0)
                {
                    continue;
                }

                if (tiles.TryGetValue(new Vector2Int(target.currentX + dx, target.currentZ + dz), out Tile tile))
                {
                    yield return tile;
                }
            }
        }
    }
}
