using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum TurnState
{
    PlayersTurn,
    PlayerActing,
    EnemysTurn,
    EnemyActing,
    GameOver
}

// Battle director: deploys both sides from the level asset, runs the player/enemy phases,
// validates every click and decides when the battle is won or lost.
// Units know nothing about this class; it owns all sequencing.

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    // Prototypes taken from the scene; extra units are cloned from these
    [SerializeField] private GridManager grid;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private EnemyAI enemy;

    public TurnState CurrentState { get; private set; } = TurnState.PlayersTurn;
    public event Action<TurnState> OnStateChanged;

    public bool CanPlayerAct => CurrentState == TurnState.PlayersTurn;
    public int Round { get; private set; } = 1;
    public Unit Selected => selected;
    public IReadOnlyList<Unit> PlayerUnits => playerUnits;
    public IReadOnlyList<Unit> EnemyUnits => enemyUnits;

    private readonly List<Unit> playerUnits = new List<Unit>();
    private readonly List<Unit> enemyUnits = new List<Unit>();
    private readonly HashSet<Tile> reachable = new HashSet<Tile>();

    private Unit selected;
    private BattleHUD hud;
    private bool battleOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (grid == null)
        {
            grid = GridManager.Instance;
        }

        BuildUnits();

        hud = gameObject.AddComponent<BattleHUD>();
        hud.Build(this);

        StartPlayerTurn();
    }

    private void Update()
    {
        // Space or Enter ends the player phase early
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
        {
            EndPlayerTurn();
        }
    }

    // ---------------------------------------------------------------- deployment

    private void BuildUnits()
    {
        List<UnitSpawn> playerSpawns = new List<UnitSpawn>();
        List<UnitSpawn> enemySpawns = new List<UnitSpawn>();

        if (grid != null && grid.Data != null)
        {
            playerSpawns.AddRange(grid.Data.playerSpawns);
            enemySpawns.AddRange(grid.Data.enemySpawns);
        }

        // Fall back to the prototypes' authored coordinates when the level defines no deployment
        if (playerSpawns.Count == 0 && player != null)
        {
            playerSpawns.Add(new UnitSpawn(UnitArchetype.Vanguard, new Vector2Int(player.currentX, player.currentZ)));
        }

        if (enemySpawns.Count == 0 && enemy != null)
        {
            enemySpawns.Add(new UnitSpawn(UnitArchetype.Raider, new Vector2Int(enemy.currentX, enemy.currentZ)));
        }

        DeploySide(player, playerSpawns, Team.Player);
        DeploySide(enemy, enemySpawns, Team.Enemy);

        if (player != null && playerUnits.Count == 0)
        {
            player.gameObject.SetActive(false);
        }

        if (enemy != null && enemyUnits.Count == 0)
        {
            enemy.gameObject.SetActive(false);
        }
    }

    private void DeploySide(Unit prototype, List<UnitSpawn> spawns, Team team)
    {
        if (prototype == null)
        {
            Debug.LogError($"[TurnManager] No prototype assigned for the {team} side.", this);
            return;
        }

        for (int i = 0; i < spawns.Count; i++)
        {
            // The scene instance doubles as the first unit, extras are clones of it
            Unit unit = i == 0 ? prototype : Instantiate(prototype.gameObject, transform).GetComponent<Unit>();

            unit.Configure(UnitStats.For(spawns[i].archetype), team, spawns[i].position);

            Tile tile = FindFreeTile(spawns[i].position);
            if (tile == null)
            {
                Debug.LogWarning($"[TurnManager] No free tile for a {team} {spawns[i].archetype}, unit skipped.", this);
                Destroy(unit.gameObject);
                continue;
            }

            unit.PlaceOnGrid(tile);
            unit.OnDied += HandleUnitDied;
            unit.OnDamaged += HandleUnitDamaged;

            if (team == Team.Player)
            {
                playerUnits.Add(unit);
            }
            else
            {
                enemyUnits.Add(unit);
            }
        }
    }

    // Nearest free tile to the requested spawn, so a bad coordinate never aborts the deployment
    private Tile FindFreeTile(Vector2Int preferred)
    {
        if (grid == null)
        {
            return null;
        }

        Tile start = grid.GetTileAtPosition(preferred);
        if (start != null && Pathfinding.CanEnter(start, null))
        {
            return start;
        }

        Vector2Int[] directions =
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0)
        };

        Queue<Vector2Int> frontier = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int> { preferred };
        frontier.Enqueue(preferred);

        while (frontier.Count > 0)
        {
            Vector2Int current = frontier.Dequeue();

            foreach (Vector2Int direction in directions)
            {
                Vector2Int next = current + direction;
                if (!visited.Add(next))
                {
                    continue;
                }

                Tile candidate = grid.GetTileAtPosition(next);
                if (candidate == null)
                {
                    continue;
                }

                if (Pathfinding.CanEnter(candidate, null))
                {
                    return candidate;
                }

                frontier.Enqueue(next);
            }
        }

        return null;
    }

    // ---------------------------------------------------------------- player phase

    private void StartPlayerTurn()
    {
        if (battleOver)
        {
            return;
        }

        foreach (Unit unit in playerUnits)
        {
            unit.ResetTurn();
        }

        selected = null;
        reachable.Clear();
        grid.ClearOverlays();
        SetState(TurnState.PlayersTurn);

        hud.SetTurn(true, Round);
        hud.SetObjective(AliveEnemies());
        hud.ShowUnit(null);
        hud.SetHint("Select a unit, then click a blue tile to move or a red enemy to attack");

        Select(NextAvailableUnit());
    }

    private Unit NextAvailableUnit()
    {
        foreach (Unit unit in playerUnits)
        {
            if (unit != null && unit.IsAlive && (unit.CanMove || unit.CanAttack))
            {
                return unit;
            }
        }

        return null;
    }

    private void Select(Unit unit)
    {
        selected = unit;
        reachable.Clear();

        if (grid != null)
        {
            grid.ClearOverlays();
        }

        if (unit == null || !unit.IsAlive)
        {
            selected = null;
            hud.ShowUnit(null);
            return;
        }

        Tile own = grid != null ? grid.GetTileAtPosition(unit.Coordinates) : null;
        if (own != null)
        {
            own.SetOverlay(TileOverlay.Select);
        }

        // Paint the movement range
        if (unit.CanMove && grid != null)
        {
            foreach (Tile cell in Pathfinding.ReachableTiles(grid.tiles, unit.currentX, unit.currentZ, unit.MoveRange, unit))
            {
                reachable.Add(cell);
                cell.SetOverlay(TileOverlay.Move);
            }
        }

        // Paint every enemy that can be struck from here
        if (unit.CanAttack)
        {
            foreach (Unit foe in enemyUnits)
            {
                if (foe == null || !foe.IsAlive || !unit.IsWithinAttackRange(foe))
                {
                    continue;
                }

                Tile foeTile = grid != null ? grid.GetTileAtPosition(foe.Coordinates) : null;
                if (foeTile != null)
                {
                    foeTile.SetOverlay(TileOverlay.Attack);
                }
            }
        }

        hud.ShowUnit(unit);
        hud.SetHint(unit.HasMoved && unit.HasAttacked
            ? "This unit has finished its actions"
            : "Blue: move   Red: attack   Click another unit to switch");
    }

    /// <summary>Entry point for every board click, called by GridManager.</summary>
    public void HandleTileClicked(Tile tile)
    {
        if (battleOver || tile == null || !CanPlayerAct)
        {
            return;
        }

        Unit occupant = tile.occupant;

        // Friendly unit: switch selection
        if (occupant != null && occupant.Side == Team.Player && occupant.IsAlive)
        {
            Select(occupant);
            Sfx.Play(SfxId.Select);
            return;
        }

        if (selected == null)
        {
            hud.SetHint("Select one of your units first");
            return;
        }

        // Enemy: attack if it is in range
        if (occupant != null && occupant.Side == Team.Enemy && occupant.IsAlive)
        {
            if (selected.CanAttack && selected.IsWithinAttackRange(occupant))
            {
                StartCoroutine(PlayerAttackRoutine(selected, occupant));
                return;
            }

            Sfx.Play(SfxId.Invalid);
            hud.SetHint(selected.HasAttacked
                ? $"{selected.DisplayName} has already attacked this round"
                : "That enemy is out of range");
            return;
        }

        // Empty tile inside the movement range: walk there
        if (reachable.Contains(tile))
        {
            List<Tile> path = new Pathfinding(grid.tiles, selected)
                .FindPath(selected.currentX, selected.currentZ, tile.gridX, tile.gridZ);

            if (path == null || path.Count <= 1)
            {
                Sfx.Play(SfxId.Invalid);
                hud.SetHint("No path to that tile");
                return;
            }

            StartCoroutine(PlayerMoveRoutine(selected, path));
            return;
        }

        Sfx.Play(SfxId.Invalid);
        hud.SetHint(selected.HasMoved
            ? $"{selected.DisplayName} has already moved this round"
            : "That tile is out of reach");
    }

    private IEnumerator PlayerMoveRoutine(Unit mover, List<Tile> path)
    {
        mover.ConsumeMove();

        SetState(TurnState.PlayerActing);
        grid.ClearOverlays();
        reachable.Clear();
        hud.SetHint("");

        yield return mover.Traverse(path);

        if (battleOver)
        {
            yield break;
        }

        SetState(TurnState.PlayersTurn);
        RefreshAfterPlayerAction();
    }

    private IEnumerator PlayerAttackRoutine(Unit attacker, Unit target)
    {
        attacker.ConsumeAttack();

        SetState(TurnState.PlayerActing);
        grid.ClearOverlays();
        reachable.Clear();
        hud.SetHint("");

        yield return attacker.AttackRoutine(target);

        if (battleOver)
        {
            yield break;
        }

        SetState(TurnState.PlayersTurn);
        RefreshAfterPlayerAction();
    }

    private void RefreshAfterPlayerAction()
    {
        if (battleOver)
        {
            return;
        }

        // Keep the acting unit selected while it still has something to do
        if (selected != null && selected.IsAlive && (selected.CanMove || selected.CanAttack))
        {
            Select(selected);
        }
        else
        {
            Select(NextAvailableUnit());
        }

        if (NextAvailableUnit() == null && !battleOver)
        {
            hud.SetHint("Every unit has acted - ending the turn");
            StartCoroutine(EndTurnAfterDelay(0.5f));
        }
    }

    private IEnumerator EndTurnAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (CanPlayerAct)
        {
            EndPlayerTurn();
        }
    }

    /// <summary>Ends the player phase, also used by the End Turn button and the keyboard shortcut.</summary>
    public void EndPlayerTurn()
    {
        if (!CanPlayerAct || battleOver)
        {
            return;
        }

        Select(null);
        StartCoroutine(EnemyPhase());
    }

    // ---------------------------------------------------------------- enemy phase

    private IEnumerator EnemyPhase()
    {
        SetState(TurnState.EnemysTurn);
        hud.SetTurn(false, Round);
        hud.SetHint("The enemy is moving...");

        yield return new WaitForSeconds(0.3f);

        foreach (Unit unit in enemyUnits.ToArray())
        {
            if (battleOver)
            {
                yield break;
            }

            if (unit == null || !unit.IsAlive)
            {
                continue;
            }

            SetState(TurnState.EnemyActing);
            unit.ResetTurn();

            // The director only knows AIInterface, never a concrete brain
            if (unit is AIInterface brain)
            {
                yield return brain.RunTurn();
            }

            hud.SetObjective(AliveEnemies());
            yield return new WaitForSeconds(0.15f);
        }

        if (battleOver)
        {
            yield break;
        }

        Round++;
        StartPlayerTurn();
    }

    // ---------------------------------------------------------------- battle end

    private void HandleUnitDamaged(Unit unit)
    {
        if (unit == selected)
        {
            hud.ShowUnit(unit);
        }
    }

    private void HandleUnitDied(Unit unit)
    {
        unit.OnDied -= HandleUnitDied;
        unit.OnDamaged -= HandleUnitDamaged;

        playerUnits.Remove(unit);
        enemyUnits.Remove(unit);

        if (selected == unit)
        {
            Select(null);
        }

        hud.SetObjective(AliveEnemies());
        StartCoroutine(EvaluateBattleEnd());
    }

    private IEnumerator EvaluateBattleEnd()
    {
        // Let the death animation finish before the result panel appears
        yield return new WaitForSeconds(0.45f);

        if (battleOver)
        {
            yield break;
        }

        if (AliveEnemies() == 0)
        {
            EndBattle(true);
        }
        else if (AlivePlayerUnits() == 0)
        {
            EndBattle(false);
        }
    }

    private void EndBattle(bool victory)
    {
        battleOver = true;

        grid.ClearOverlays();
        Select(null);
        SetState(TurnState.GameOver);

        hud.SetHint(string.Empty);
        hud.ShowResult(victory, Round);
        Sfx.Play(victory ? SfxId.Victory : SfxId.Defeat);
    }

    public void RestartBattle()
    {
        // Reload whichever scene is running, so the game works from any entry point
        Scene active = SceneManager.GetActiveScene();
        if (active.buildIndex >= 0)
        {
            SceneManager.LoadScene(active.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(active.name);
        }
    }

    private int AliveEnemies() => CountAlive(enemyUnits);

    private int AlivePlayerUnits() => CountAlive(playerUnits);

    private static int CountAlive(List<Unit> units)
    {
        int alive = 0;
        foreach (Unit unit in units)
        {
            if (unit != null && unit.IsAlive)
            {
                alive++;
            }
        }

        return alive;
    }

    // ---------------------------------------------------------------- state

    private void SetState(TurnState state)
    {
        if (CurrentState == state)
        {
            return;
        }

        CurrentState = state;
        OnStateChanged?.Invoke(state);
    }
}
