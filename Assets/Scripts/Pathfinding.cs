using System.Collections.Generic;
using UnityEngine;

// Custom grid based A* using a Manhattan distance heuristic. No NavMesh, no colliders.
// A tile can be entered when it is walkable and no *other* unit stands on it.

public class Pathfinding
{
    private const int MoveCost = 10; // integers instead of floats so costs stay exact

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(0, 1),
        new Vector2Int(0, -1),
        new Vector2Int(-1, 0),
        new Vector2Int(1, 0)
    };

    private readonly Dictionary<Vector2Int, Tile> gridTiles;
    private readonly Unit mover;
    private readonly List<Tile> neighbourBuffer = new List<Tile>(4);

    /// <param name="mover">Unit that will walk the path; its own tile is not treated as blocked.</param>
    public Pathfinding(Dictionary<Vector2Int, Tile> existingGrid, Unit mover = null)
    {
        gridTiles = existingGrid;
        this.mover = mover;
    }

    public List<Tile> FindPath(int startX, int startZ, int endX, int endZ)
    {
        Tile startNode = GetTile(startX, startZ);
        Tile endNode = GetTile(endX, endZ);

        // Safety for non-square grid dimensions, unreachable goals and occupied goals
        if (startNode == null || endNode == null || !CanEnter(endNode, mover))
        {
            return null;
        }

        List<Tile> openList = new List<Tile> { startNode };
        List<Tile> closedList = new List<Tile>();

        // Refresh the shared node state before searching
        foreach (KeyValuePair<Vector2Int, Tile> entry in gridTiles)
        {
            Tile pathNode = entry.Value;
            pathNode.gcost = int.MaxValue;
            pathNode.previousTile = null;
        }

        startNode.gcost = 0;
        startNode.hcost = DistanceCost(startNode, endNode);

        while (openList.Count > 0)
        {
            Tile currentNode = LowestFCost(openList);

            if (currentNode == endNode)
            {
                return CalculatePath(endNode);
            }

            openList.Remove(currentNode);
            closedList.Add(currentNode);

            neighbourBuffer.Clear();
            CollectNeighbours(currentNode);

            foreach (Tile neighbour in neighbourBuffer)
            {
                // Skip obstacles, occupied tiles and already expanded nodes
                if (closedList.Contains(neighbour) || !CanEnter(neighbour, mover))
                {
                    continue;
                }

                int moveCost = currentNode.gcost + DistanceCost(currentNode, neighbour);

                if (moveCost < neighbour.gcost)
                {
                    neighbour.previousTile = currentNode;
                    neighbour.gcost = moveCost;
                    neighbour.hcost = DistanceCost(neighbour, endNode);

                    if (!openList.Contains(neighbour))
                    {
                        openList.Add(neighbour);
                    }
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Every tile the unit can reach within the given number of steps, excluding the tile it stands on.
    /// Used both to paint the movement overlay and to validate a click.
    /// </summary>
    public static List<Tile> ReachableTiles(Dictionary<Vector2Int, Tile> tiles, int startX, int startZ, int range, Unit mover)
    {
        List<Tile> reachable = new List<Tile>();
        Tile start = GetTileFrom(tiles, startX, startZ);
        if (start == null || range <= 0)
        {
            return reachable;
        }

        HashSet<Tile> visited = new HashSet<Tile> { start };
        Queue<KeyValuePair<Tile, int>> frontier = new Queue<KeyValuePair<Tile, int>>();
        frontier.Enqueue(new KeyValuePair<Tile, int>(start, 0));

        while (frontier.Count > 0)
        {
            KeyValuePair<Tile, int> current = frontier.Dequeue();
            if (current.Value >= range)
            {
                continue;
            }

            foreach (Vector2Int direction in Directions)
            {
                Tile neighbour = GetTileFrom(tiles, current.Key.gridX + direction.x, current.Key.gridZ + direction.y);
                if (neighbour == null || visited.Contains(neighbour) || !CanEnter(neighbour, mover))
                {
                    continue;
                }

                visited.Add(neighbour);
                reachable.Add(neighbour);
                frontier.Enqueue(new KeyValuePair<Tile, int>(neighbour, current.Value + 1));
            }
        }

        return reachable;
    }

    /// <summary>True when the tile exists, is walkable and is not held by another unit.</summary>
    public static bool CanEnter(Tile tile, Unit unit)
    {
        if (tile == null || !tile.isWalkable)
        {
            return false;
        }

        return tile.occupant == null || tile.occupant == unit;
    }

    private Tile GetTile(int x, int z) => GetTileFrom(gridTiles, x, z);

    private static Tile GetTileFrom(Dictionary<Vector2Int, Tile> tiles, int x, int z)
    {
        if (tiles == null)
        {
            return null;
        }

        return tiles.TryGetValue(new Vector2Int(x, z), out Tile tile) ? tile : null;
    }

    // Fills the reusable buffer so expansion does not allocate every iteration
    private void CollectNeighbours(Tile node)
    {
        neighbourBuffer.Clear();
        foreach (Vector2Int direction in Directions)
        {
            Tile tile = GetTile(node.gridX + direction.x, node.gridZ + direction.y);
            if (tile != null)
            {
                neighbourBuffer.Add(tile);
            }
        }
    }

    // Manhattan distance, multiplied by the move cost so everything stays integral
    private static int DistanceCost(Tile a, Tile b)
    {
        return MoveCost * (Mathf.Abs(a.gridX - b.gridX) + Mathf.Abs(a.gridZ - b.gridZ));
    }

    private static Tile LowestFCost(List<Tile> nodes)
    {
        Tile best = nodes[0];
        for (int i = 1; i < nodes.Count; i++)
        {
            if (nodes[i].fcost < best.fcost)
            {
                best = nodes[i];
            }
        }

        return best;
    }

    private static List<Tile> CalculatePath(Tile end)
    {
        List<Tile> path = new List<Tile> { end };
        Tile current = end;

        while (current.previousTile != null)
        {
            path.Add(current.previousTile);
            current = current.previousTile;
        }

        path.Reverse();
        return path;
    }
}
