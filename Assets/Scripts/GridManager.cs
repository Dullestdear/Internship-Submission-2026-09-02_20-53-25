using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// Composition root for the board: builds the grid from the level asset, spawns obstacles,
// and turns the mouse into a tile under the cursor.
// Picking is done mathematically against a plane, so tiles need no colliders at all.

public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [Header("Board")]
    [SerializeField] private Transform boardBase;
    // The tiles are flat cubes centred on y = 0, so their top face sits at 0.05
    [SerializeField] private float tileSurfaceY = 0.05f;

    [Header("Lighting")]
    [SerializeField] private Light boardLight;
    [SerializeField] private float intensityPerTile = 10f;

    [Header("Camera")]
    [SerializeField] private float offset = 4f;

    [Header("Prefabs & data")]
    [SerializeField] private Tile tile;
    [SerializeField] private GameObject obstacle;
    [SerializeField] private ObstacleData dataObstacle;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI coordinatesText;

    // Width/Height are the dimensions the rest of the game reads
    public int Width { get; private set; }
    public int Height { get; private set; }
    public ObstacleData Data => dataObstacle;

    // Grid cells by coordinate, shared with the pathfinder and the battle director
    public Dictionary<Vector2Int, Tile> tiles;

    public IEnumerable<Tile> AllTiles => tiles.Values;

    private Transform tilesContainer;
    private Transform obstaclesContainer;
    private Tile hoveredTile;

    private void Awake()
    {
        Instance = this;
        BuildLevel();
    }

    private void BuildLevel()
    {
        if (dataObstacle == null)
        {
            Debug.LogError("[GridManager] No ObstacleData assigned, falling back to an empty 8x8 board.", this);
            Width = 8;
            Height = 8;
        }
        else
        {
            Width = Mathf.Max(1, dataObstacle.gridWidth);
            Height = Mathf.Max(1, dataObstacle.gridHeight);
        }

        GenerateGrid();
        SpawnObstacles();
        AdjustCamera();
        AdjustLight();
        AdjustBoardBase();
    }

    // ---------------------------------------------------------------- construction

    private void GenerateGrid()
    {
        tiles = new Dictionary<Vector2Int, Tile>();

        // Group the tiles so the hierarchy stays readable at runtime
        tilesContainer = new GameObject("Tiles Container").transform;
        tilesContainer.SetParent(transform);

        for (int x = 0; x < Width; x++)
        {
            for (int z = 0; z < Height; z++)
            {
                Tile spawnedTile = Instantiate(tile, new Vector3(x, 0f, z), Quaternion.identity, tilesContainer);
                spawnedTile.name = $"x:{x},z:{z}";

                // Grid coordinates drive the Manhattan heuristic
                spawnedTile.gridX = x;
                spawnedTile.gridZ = z;

                // Checkerboard pattern from index parity
                bool offsetColour = (x % 2 == 0 && z % 2 != 0) || (x % 2 != 0 && z % 2 == 0);
                spawnedTile.Init(offsetColour);

                tiles[new Vector2Int(x, z)] = spawnedTile;
            }
        }

        // The template doubles as a visible tile in the scene; hide it so it does not
        // z-fight with the cell it inspired
        if (tile != null)
        {
            tile.gameObject.SetActive(false);
        }
    }

    private void SpawnObstacles()
    {
        if (dataObstacle == null || obstacle == null)
        {
            return;
        }

        obstaclesContainer = new GameObject("Obstacles Container").transform;
        obstaclesContainer.SetParent(transform);

        // Never block a tile a unit is meant to deploy on
        HashSet<Vector2Int> reserved = new HashSet<Vector2Int>();
        foreach (UnitSpawn spawn in dataObstacle.playerSpawns)
        {
            reserved.Add(spawn.position);
        }

        foreach (UnitSpawn spawn in dataObstacle.enemySpawns)
        {
            reserved.Add(spawn.position);
        }

        HashSet<Vector2Int> placed = new HashSet<Vector2Int>();

        foreach (Vector2Int coordinate in dataObstacle.Obstacle)
        {
            if (reserved.Contains(coordinate))
            {
                Debug.LogWarning($"[GridManager] Obstacle at {coordinate} overlaps a unit spawn and was skipped.", this);
                continue;
            }

            if (!placed.Add(coordinate))
            {
                continue;
            }

            if (tiles.TryGetValue(coordinate, out Tile target))
            {
                // Spawn slightly above the tile so the model sits on it instead of inside it
                Vector3 spawnPosition = target.transform.position + new Vector3(0f, 0.1f, 0f);
                Instantiate(obstacle, spawnPosition, Quaternion.identity, obstaclesContainer);

                target.isWalkable = false;
            }
            else
            {
                Debug.LogWarning($"[GridManager] Obstacle at {coordinate} is outside the board and was skipped.", this);
            }
        }
    }

    // ---------------------------------------------------------------- queries

    public Tile GetTileAtPosition(Vector2Int position)
    {
        return tiles != null && tiles.TryGetValue(position, out Tile found) ? found : null;
    }

    /// <summary>Clears every movement/attack overlay (used between selections and turns).</summary>
    public void ClearOverlays()
    {
        if (tiles == null)
        {
            return;
        }

        foreach (Tile cell in tiles.Values)
        {
            cell.SetOverlay(TileOverlay.None);
        }
    }

    // ---------------------------------------------------------------- input

    private void Update()
    {
        // Safety for no mouse device or no main camera
        if (Mouse.current == null || Camera.main == null || tiles == null)
        {
            return;
        }

        Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, tileSurfaceY, 0f));
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (groundPlane.Raycast(ray, out float enter))
        {
            Vector3 hitPoint = ray.GetPoint(enter);

            // FloorToInt(position + 0.5) maps [-0.5, 0.5) onto the centred tile index
            int targetX = Mathf.FloorToInt(hitPoint.x + 0.5f);
            int targetZ = Mathf.FloorToInt(hitPoint.z + 0.5f);

            if (targetX >= 0 && targetX < Width && targetZ >= 0 && targetZ < Height)
            {
                Tile selected = GetTileAtPosition(new Vector2Int(targetX, targetZ));
                if (selected != null)
                {
                    if (hoveredTile != null && hoveredTile != selected)
                    {
                        hoveredTile.SetHover(false);
                    }

                    selected.SetHover(true);
                    hoveredTile = selected;

                    if (coordinatesText != null)
                    {
                        coordinatesText.text = $"X: {selected.gridX}  |  Z: {selected.gridZ}";
                    }

                    // Clicks that land on the HUD belong to the HUD, not the board
                    if (Mouse.current.leftButton.wasPressedThisFrame && !PointerOverUI())
                    {
                        TurnManager.Instance?.HandleTileClicked(selected);
                    }

                    return;
                }
            }
        }

        // Cursor left the board (or missed the plane): drop the hover highlight
        if (hoveredTile != null)
        {
            hoveredTile.SetHover(false);
            hoveredTile = null;
        }
    }

    private static bool PointerOverUI()
    {
        EventSystem events = EventSystem.current;
        return events != null && events.IsPointerOverGameObject();
    }

    // ---------------------------------------------------------------- presentation

    private void AdjustCamera()
    {
        // Centre of the grid
        float centreX = Width / 2f - 0.5f;
        float centreZ = Height / 2f - 0.5f;

        // Fixed isometric framing
        Camera.main.transform.rotation = Quaternion.Euler(30f, 45f, 0f);

        const float distance = 20f;
        Camera.main.transform.position = new Vector3(centreX - distance - offset, distance, centreZ - distance - offset);

        // Fit the rotated footprint, including the aspect ratio so tall grids stay on screen.
        // The extra margin keeps the outer tiles clear of the HUD panels.
        float diagonal = (Width + Height) * 0.7071f;
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float requiredSize = diagonal / 2f + 1.5f;

        Camera.main.orthographic = true;
        Camera.main.orthographicSize = Mathf.Max(requiredSize, requiredSize / aspect) * 1.05f;
    }

    private void AdjustLight()
    {
        if (boardLight == null)
        {
            return;
        }

        float centreX = Width / 2f - 0.5f;
        float centreZ = Height / 2f - 0.5f;

        boardLight.transform.position = new Vector3(centreX, boardLight.transform.position.y, centreZ);

        // Flux scales with board area so bigger boards do not get dimmer
        float maxSize = Mathf.Max(Width, Height);
        boardLight.intensity = maxSize * intensityPerTile;
    }

    private void AdjustBoardBase()
    {
        if (boardBase == null)
        {
            return;
        }

        // Centre the plinth under the grid and add a small border on every side
        boardBase.position = new Vector3(Width / 2f - 0.5f, -0.5f, Height / 2f - 0.5f);
        boardBase.localScale = new Vector3(Width + 0.4f, 1f, Height + 0.4f);
    }
}
