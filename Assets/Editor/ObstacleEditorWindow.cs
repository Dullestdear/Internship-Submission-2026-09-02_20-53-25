using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Grid authoring tool (Tools > Obstacle Editor).
// Paints blocked tiles and unit spawns straight into the level asset, so a level can be
// designed without ever touching the 10x10 board at runtime.

public class ObstacleEditorWindow : EditorWindow
{
    private enum PaintMode
    {
        Obstacle,
        PlayerSpawn,
        EnemySpawn,
        Erase
    }

    private static readonly Color ObstacleColour = new Color(0.35f, 0.36f, 0.42f);
    private static readonly Color PlayerColour = new Color(0.30f, 0.75f, 0.50f);
    private static readonly Color EnemyColour = new Color(0.85f, 0.38f, 0.34f);
    private static readonly Color EmptyColour = new Color(0.20f, 0.21f, 0.25f);

    private static readonly string[] ModeLabels = { "Obstacle", "Player", "Enemy", "Erase" };

    private Vector2 scrollingPosition;
    private ObstacleData targetData;

    private PaintMode mode = PaintMode.Obstacle;
    private UnitArchetype playerArchetype = UnitArchetype.Vanguard;
    private UnitArchetype enemyArchetype = UnitArchetype.Raider;

    [MenuItem("Tools/Obstacle Editor")]
    public static void OpenWindow()
    {
        GetWindow<ObstacleEditorWindow>("Grid Editor");
    }

    private void OnGUI()
    {
        GUILayout.Label("Level Layout", EditorStyles.boldLabel);
        GUILayout.Label("Click a cell to paint the current tool. Clicking a matching cell removes it.",
            EditorStyles.miniLabel);

        targetData = (ObstacleData)EditorGUILayout.ObjectField("Target Data", targetData, typeof(ObstacleData), false);

        if (targetData == null)
        {
            EditorGUILayout.HelpBox("Assign an ObstacleData asset to start editing.", MessageType.Info);
            return;
        }

        EditorGUILayout.Space(6);
        DrawHeader();
        EditorGUILayout.Space(6);
        DrawTools();
        EditorGUILayout.Space(6);
        DrawGrid();
        EditorGUILayout.Space(6);
        DrawFooter();
    }

    // ---------------------------------------------------------------- sections

    private void DrawHeader()
    {
        EditorGUI.BeginChangeCheck();

        string levelName = EditorGUILayout.TextField("Level Name", targetData.levelName);
        int width = EditorGUILayout.IntField("Width", targetData.gridWidth);
        int height = EditorGUILayout.IntField("Height", targetData.gridHeight);

        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(targetData, "Edit Level Header");

            targetData.levelName = levelName;
            targetData.gridWidth = Mathf.Max(1, width);
            targetData.gridHeight = Mathf.Max(1, height);

            // Shrinking the board must not leave coordinates pointing outside it
            targetData.PruneOutOfBounds();
            EditorUtility.SetDirty(targetData);
        }

        EditorGUILayout.LabelField(
            $"{targetData.playerSpawns.Count} player units   |   " +
            $"{targetData.enemySpawns.Count} enemy units   |   " +
            $"{targetData.Obstacle.Count} blocked tiles",
            EditorStyles.miniLabel);
    }

    private void DrawTools()
    {
        mode = (PaintMode)GUILayout.Toolbar((int)mode, ModeLabels);

        if (mode == PaintMode.PlayerSpawn)
        {
            playerArchetype = (UnitArchetype)EditorGUILayout.EnumPopup("Archetype", playerArchetype);
            DrawStats(playerArchetype);
        }
        else if (mode == PaintMode.EnemySpawn)
        {
            enemyArchetype = (UnitArchetype)EditorGUILayout.EnumPopup("Archetype", enemyArchetype);
            DrawStats(enemyArchetype);
        }
    }

    private static void DrawStats(UnitArchetype archetype)
    {
        UnitStats stats = UnitStats.For(archetype);
        EditorGUILayout.LabelField(stats.Label,
            $"HP {stats.Health}   DMG {stats.Damage}   MOV {stats.MoveRange}   RNG {stats.AttackRange}",
            EditorStyles.miniLabel);
    }

    private void DrawGrid()
    {
        scrollingPosition = EditorGUILayout.BeginScrollView(scrollingPosition);

        // Row 0 is drawn at the bottom so the window matches the board's orientation
        for (int z = targetData.gridHeight - 1; z >= 0; z--)
        {
            EditorGUILayout.BeginHorizontal();
            for (int x = 0; x < targetData.gridWidth; x++)
            {
                DrawCell(new Vector2Int(x, z));
            }
            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawCell(Vector2Int cell)
    {
        bool obstacle = targetData.Obstacle.Contains(cell);
        int playerIndex = targetData.playerSpawns.FindIndex(spawn => spawn.position == cell);
        int enemyIndex = targetData.enemySpawns.FindIndex(spawn => spawn.position == cell);

        string marker = obstacle ? "X" : playerIndex >= 0 ? "P" : enemyIndex >= 0 ? "E" : "-";

        Color previous = GUI.backgroundColor;
        GUI.backgroundColor = obstacle
            ? ObstacleColour
            : playerIndex >= 0
                ? PlayerColour
                : enemyIndex >= 0
                    ? EnemyColour
                    : EmptyColour;

        if (GUILayout.Button($"{marker}\n{cell.x},{cell.y}", GUILayout.Width(52), GUILayout.Height(40)))
        {
            Paint(cell);
        }

        GUI.backgroundColor = previous;
    }

    private void DrawFooter()
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Clear Obstacles"))
        {
            Undo.RecordObject(targetData, "Clear Obstacles");
            targetData.Obstacle.Clear();
            EditorUtility.SetDirty(targetData);
        }

        if (GUILayout.Button("Clear Player Spawns"))
        {
            Undo.RecordObject(targetData, "Clear Player Spawns");
            targetData.playerSpawns.Clear();
            EditorUtility.SetDirty(targetData);
        }

        if (GUILayout.Button("Clear Enemy Spawns"))
        {
            Undo.RecordObject(targetData, "Clear Enemy Spawns");
            targetData.enemySpawns.Clear();
            EditorUtility.SetDirty(targetData);
        }

        EditorGUILayout.EndHorizontal();

        int stray = CountInvalid();
        int overlaps = CountOverlaps();

        if (stray == 0 && overlaps == 0)
        {
            EditorGUILayout.HelpBox("Level data is valid.", MessageType.Info);
            return;
        }

        EditorGUILayout.HelpBox(
            $"{stray} entr{(stray == 1 ? "y" : "ies")} outside the board, {overlaps} tile conflict(s). " +
            "Conflicts are skipped at runtime but should be cleaned up.",
            MessageType.Warning);

        if (GUILayout.Button("Clean Up Data"))
        {
            Undo.RecordObject(targetData, "Clean Up Level Data");
            CleanUp();
            EditorUtility.SetDirty(targetData);
        }
    }

    // ---------------------------------------------------------------- editing

    private void Paint(Vector2Int cell)
    {
        Undo.RecordObject(targetData, "Paint Level Tile");

        switch (mode)
        {
            case PaintMode.Obstacle:
                if (targetData.Obstacle.Contains(cell))
                {
                    targetData.Obstacle.Remove(cell);
                }
                else
                {
                    // A tile can be blocked or hold a unit, never both
                    targetData.playerSpawns.RemoveAll(spawn => spawn.position == cell);
                    targetData.enemySpawns.RemoveAll(spawn => spawn.position == cell);
                    targetData.Obstacle.Add(cell);
                }
                break;

            case PaintMode.PlayerSpawn:
                PlaceSpawn(targetData.playerSpawns, targetData.enemySpawns, cell, playerArchetype);
                targetData.Obstacle.Remove(cell);
                break;

            case PaintMode.EnemySpawn:
                PlaceSpawn(targetData.enemySpawns, targetData.playerSpawns, cell, enemyArchetype);
                targetData.Obstacle.Remove(cell);
                break;

            default:
                targetData.Obstacle.Remove(cell);
                targetData.playerSpawns.RemoveAll(spawn => spawn.position == cell);
                targetData.enemySpawns.RemoveAll(spawn => spawn.position == cell);
                break;
        }

        EditorUtility.SetDirty(targetData);
    }

    // Adds a spawn, promotes an existing one to the selected archetype, or toggles it off
    private static void PlaceSpawn(List<UnitSpawn> side, List<UnitSpawn> otherSide, Vector2Int cell,
        UnitArchetype archetype)
    {
        otherSide.RemoveAll(spawn => spawn.position == cell);

        int index = side.FindIndex(spawn => spawn.position == cell);
        if (index < 0)
        {
            side.Add(new UnitSpawn(archetype, cell));
        }
        else if (side[index].archetype == archetype)
        {
            side.RemoveAt(index);
        }
        else
        {
            side[index] = new UnitSpawn(archetype, cell);
        }
    }

    private int CountInvalid()
    {
        int invalid = 0;

        foreach (Vector2Int coordinate in targetData.Obstacle)
        {
            if (!targetData.IsInside(coordinate))
            {
                invalid++;
            }
        }

        foreach (UnitSpawn spawn in targetData.playerSpawns)
        {
            if (!targetData.IsInside(spawn.position))
            {
                invalid++;
            }
        }

        foreach (UnitSpawn spawn in targetData.enemySpawns)
        {
            if (!targetData.IsInside(spawn.position))
            {
                invalid++;
            }
        }

        return invalid;
    }

    private int CountOverlaps()
    {
        int overlaps = 0;

        foreach (UnitSpawn spawn in targetData.playerSpawns)
        {
            if (targetData.Obstacle.Contains(spawn.position)
                || targetData.enemySpawns.Exists(other => other.position == spawn.position)
                || targetData.playerSpawns.FindAll(other => other.position == spawn.position).Count > 1)
            {
                overlaps++;
            }
        }

        foreach (UnitSpawn spawn in targetData.enemySpawns)
        {
            if (targetData.Obstacle.Contains(spawn.position)
                || targetData.enemySpawns.FindAll(other => other.position == spawn.position).Count > 1)
            {
                overlaps++;
            }
        }

        return overlaps;
    }

    private void CleanUp()
    {
        targetData.PruneOutOfBounds();

        // One unit per tile: the first entry wins, the rest are dropped
        HashSet<Vector2Int> taken = new HashSet<Vector2Int>();
        RemoveDuplicates(targetData.playerSpawns, taken);
        RemoveDuplicates(targetData.enemySpawns, taken);

        for (int i = targetData.Obstacle.Count - 1; i >= 0; i--)
        {
            if (taken.Contains(targetData.Obstacle[i]))
            {
                targetData.Obstacle.RemoveAt(i);
            }
        }
    }

    private static void RemoveDuplicates(List<UnitSpawn> spawns, HashSet<Vector2Int> taken)
    {
        for (int i = spawns.Count - 1; i >= 0; i--)
        {
            if (!taken.Add(spawns[i].position))
            {
                spawns.RemoveAt(i);
            }
        }
    }
}
