using System.Collections.Generic;
using UnityEngine;

// Level asset: grid size, blocked tiles and the opening deployment of both sides.
// Authored through Tools > Obstacle Editor, read by GridManager and TurnManager at runtime.

[CreateAssetMenu(fileName = "ObstacleData", menuName = "ScriptableObjects/Level Layout")]
public class ObstacleData : ScriptableObject
{
    [Header("Identity")]
    public string levelName = "Crimson Crossing";

    [Header("Grid Dimensions")]
    public int gridHeight = 10;
    public int gridWidth = 10;

    [Header("Blocked tiles")]
    public List<Vector2Int> Obstacle = new List<Vector2Int>();

    [Header("Deployment")]
    public List<UnitSpawn> playerSpawns = new List<UnitSpawn>();
    public List<UnitSpawn> enemySpawns = new List<UnitSpawn>();

    public bool IsInside(Vector2Int position)
    {
        return position.x >= 0 && position.x < gridWidth && position.y >= 0 && position.y < gridHeight;
    }

    public bool IsObstacle(Vector2Int position)
    {
        return Obstacle.Contains(position);
    }

    /// <summary>
    /// Drops obstacle and spawn entries that fall outside the board. Without this, shrinking the
    /// grid silently leaves stale coordinates behind that never spawn anything.
    /// </summary>
    public void PruneOutOfBounds()
    {
        for (int i = Obstacle.Count - 1; i >= 0; i--)
        {
            if (!IsInside(Obstacle[i]))
            {
                Obstacle.RemoveAt(i);
            }
        }

        for (int i = playerSpawns.Count - 1; i >= 0; i--)
        {
            if (!IsInside(playerSpawns[i].position))
            {
                playerSpawns.RemoveAt(i);
            }
        }

        for (int i = enemySpawns.Count - 1; i >= 0; i--)
        {
            if (!IsInside(enemySpawns[i].position))
            {
                enemySpawns.RemoveAt(i);
            }
        }
    }

    private void OnValidate()
    {
        gridWidth = Mathf.Max(1, gridWidth);
        gridHeight = Mathf.Max(1, gridHeight);
        PruneOutOfBounds();
    }
}
