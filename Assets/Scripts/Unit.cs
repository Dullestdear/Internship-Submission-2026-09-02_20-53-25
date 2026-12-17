using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Shared behaviour for every actor on the board: stats, grid position, tile occupancy,
// hop movement, attacks, damage and death.
// PlayerMovement and EnemyAI only add a control policy on top of this class.

public abstract class Unit : MonoBehaviour
{
    // keeps the model resting on the tile instead of sinking into it
    private const float SurfaceOffset = 0.1f;
    private const float HopDuration = 0.3f;
    private const float HopHeight = 0.5f;

    [Header("Identity")]
    [SerializeField] protected string displayName = "Unit";
    [SerializeField] protected Team team = Team.Player;

    [Header("Stats")]
    [SerializeField] protected int maxHealth = 6;
    [SerializeField] protected int attackDamage = 2;
    [SerializeField] protected int moveRange = 3;
    [SerializeField] protected int attackRange = 1;

    [Header("Grid coordinates (also used as the spawn point)")]
    public int currentX;
    public int currentZ;

    // The battle director listens to these instead of polling the unit every frame
    public event Action<Unit> OnMoveCompleted;
    public event Action<Unit> OnAttackCompleted;
    public event Action<Unit> OnDamaged;
    public event Action<Unit> OnDied;

    private bool isMoving;
    private bool isAttacking;
    private bool isDying;
    private Tile currentTile;
    private HealthPips pips;

    public string DisplayName => displayName;
    public Team Side => team;
    public int MaxHealth => maxHealth;
    public int Health { get; private set; }
    public int AttackDamage => attackDamage;
    public int MoveRange => moveRange;
    public int AttackRange => attackRange;
    public Tile CurrentTile => currentTile;
    public Vector2Int Coordinates => new Vector2Int(currentX, currentZ);

    public bool IsAlive => Health > 0;
    public bool IsBusy => isMoving || isAttacking || isDying;

    // One move and one attack action per unit per round
    public bool HasMoved { get; private set; }
    public bool HasAttacked { get; private set; }
    public bool CanMove => IsAlive && !HasMoved && !IsBusy;
    public bool CanAttack => IsAlive && !HasAttacked && !IsBusy;

    /// <summary>Applies archetype stats and paints the model in the team colour.</summary>
    public void Configure(UnitStats stats, Team side, Vector2Int spawn, bool useDefaultVisuals = true)
    {
        displayName = stats.Label;
        team = side;
        maxHealth = stats.Health;
        attackDamage = stats.Damage;
        moveRange = stats.MoveRange;
        attackRange = stats.AttackRange;

        Health = maxHealth;
        currentX = spawn.x;
        currentZ = spawn.y;
        transform.name = $"{side} {stats.Label}";

        if (!useDefaultVisuals) return;
        Tint(stats.Tint);

        pips = HealthPips.Attach(this);
        pips.Refresh();
    }

    /// <summary>Puts the unit on a tile and takes ownership of it.</summary>
    public void PlaceOnGrid(Tile tile)
    {
        if (tile == null)
        {
            return;
        }

        ReleaseTile();
        currentTile = tile;
        currentX = tile.gridX;
        currentZ = tile.gridZ;
        tile.occupant = this;
        transform.position = tile.transform.position + Vector3.up * SurfaceOffset;
    }

    private void ReleaseTile()
    {
        if (currentTile != null && currentTile.occupant == this)
        {
            currentTile.occupant = null;
        }
    }

    public void ResetTurn()
    {
        HasMoved = false;
        HasAttacked = false;
    }

    public void ConsumeMove() => HasMoved = true;

    public void ConsumeAttack() => HasAttacked = true;

    /// <summary>Manhattan distance, matching the 4-way A* movement rules.</summary>
    public int DistanceTo(Unit other)
    {
        return Mathf.Abs(currentX - other.currentX) + Mathf.Abs(currentZ - other.currentZ);
    }

    public bool IsWithinAttackRange(Unit other)
    {
        return IsAlive && other.IsAlive && DistanceTo(other) <= attackRange;
    }

    // ---------------------------------------------------------------- movement

    /// <summary>Fire and forget movement, used by the player phase.</summary>
    public void MoveAlongPath(List<Tile> path)
    {
        if (CanStartMove(path))
        {
            StartCoroutine(MoveRoutine(path));
        }
    }

    /// <summary>Awaitable movement, used by the enemy phase.</summary>
    public IEnumerator Traverse(List<Tile> path)
    {
        if (CanStartMove(path))
        {
            yield return MoveRoutine(path);
        }
    }

    private bool CanStartMove(List<Tile> path)
    {
        return !IsBusy && path != null && path.Count > 1;
    }

    private IEnumerator MoveRoutine(List<Tile> path)
    {
        isMoving = true;

        // Index 0 is the tile the unit already stands on
        for (int i = 1; i < path.Count; i++)
        {
            Tile target = path[i];

            Vector3 startPos = transform.position;
            Vector3 targetPos = target.transform.position + Vector3.up * SurfaceOffset;
            float elapsed = 0f;

            while (elapsed < HopDuration)
            {
                elapsed += Time.deltaTime;
                float percentage = Mathf.Clamp01(elapsed / HopDuration);

                // Face the direction of travel, Y locked so the model never tilts into the floor
                Vector3 direction = targetPos - startPos;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(direction);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 12f * Time.deltaTime);
                }

                Vector3 latestPos = Vector3.Lerp(startPos, targetPos, percentage);
                latestPos.y += Mathf.Sin(percentage * Mathf.PI) * HopHeight;
                transform.position = latestPos;

                yield return null;
            }

            // Snap exactly onto the tile and move occupancy with the unit
            transform.position = targetPos;
            PlaceOnGrid(target);

            if (i < path.Count - 1)
            {
                Sfx.Play(SfxId.Step);
            }
        }

        isMoving = false;
        OnMoveCompleted?.Invoke(this);
    }

    // ---------------------------------------------------------------- combat

    /// <summary>Fire and forget attack used by the player phase.</summary>
    public void BeginAttack(Unit target)
    {
        if (IsBusy || target == null || !target.IsAlive)
        {
            return;
        }

        StartCoroutine(AttackRoutine(target));
    }

    /// <summary>Awaitable attack used by the enemy phase.</summary>
    public IEnumerator AttackRoutine(Unit target)
    {
        if (target == null || !target.IsAlive)
        {
            yield break;
        }

        isAttacking = true;

        Vector3 home = transform.position;
        Vector3 direction = target.transform.position - home;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        Vector3 lunge = home + direction.normalized * 0.35f;

        // Step into the target
        float elapsed = 0f;
        const float lungeTime = 0.12f;
        while (elapsed < lungeTime)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(home, lunge, elapsed / lungeTime);
            yield return null;
        }

        // Impact
        target.TakeDamage(attackDamage);

        // Step back home
        elapsed = 0f;
        const float returnTime = 0.18f;
        while (elapsed < returnTime)
        {
            elapsed += Time.deltaTime;
            transform.position = Vector3.Lerp(lunge, home, elapsed / returnTime);
            yield return null;
        }

        transform.position = home;
        isAttacking = false;
        OnAttackCompleted?.Invoke(this);
    }

    public void TakeDamage(int amount)
    {
        if (!IsAlive || amount <= 0)
        {
            return;
        }

        Health = Mathf.Max(0, Health - amount);
        pips?.Refresh();
        OnDamaged?.Invoke(this);

        Sfx.Play(team == Team.Player ? SfxId.Hurt : SfxId.Hit);
        BattleHUD.Instance?.Popup(transform.position + Vector3.up * 1.1f, $"-{amount}",
            team == Team.Player ? new Color(1f, 0.55f, 0.45f) : new Color(1f, 0.85f, 0.35f));

        if (Health <= 0)
        {
            StartCoroutine(DieRoutine());
        }
    }

    private IEnumerator DieRoutine()
    {
        isDying = true;
        ReleaseTile();
        if (team != Team.Player) Sfx.Play(SfxId.Death);

        if (pips != null)
        {
            pips.Dispose();
            pips = null;
        }

        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        const float deathTime = 0.28f;

        while (elapsed < deathTime)
        {
            elapsed += Time.deltaTime;
            float percentage = Mathf.Clamp01(elapsed / deathTime);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, percentage);
            transform.Rotate(Vector3.up, 540f * Time.deltaTime, Space.World);
            yield return null;
        }

        OnDied?.Invoke(this);
        Destroy(gameObject);
    }

    // ---------------------------------------------------------------- visuals

    private void Tint(Color colour)
    {
        // Multiply the Kenney colour map instead of replacing it so the model keeps its shading
        Color mixed = Color.Lerp(Color.white, colour, 0.6f);
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            renderer.material.color = mixed;
        }
    }
}
