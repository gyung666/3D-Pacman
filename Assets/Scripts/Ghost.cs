using System.Collections.Generic;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Personality (classic Pac-Man style): 0 = direct chase, 1 = ambush ahead of player,
    // 2 = flank from the side, 3 = scatter to a corner until player is close, then chase.
    public int personality;
    public Vector2Int scatterCell;

    // Kept below the player's walk speed (2.2) on purpose: once the player's stamina locks out
    // during a chase, they're forced to walk, and if the ghost were faster than a walk the lockout
    // would be an automatic catch no matter how much stamina they started with. Below walk speed,
    // a stamina lockout is a close call decided by positioning, not a guaranteed loss.
    public float moveSpeed = 2f;
    public float fleeSpeedMultiplier = 0.85f;
    public float catchRadius = 0.9f;
    // Berserk only kicks in from this stage onward (see maxBerserkSpeedBoost below).
    public int berserkStartStage = 4;
    // Smoothing time for the close-quarters direct chase below — gives the ghost a bit of turning
    // inertia instead of a zero-turn-radius homing lock, so a well-timed sidestep in a dead end can
    // actually create a gap to slip through instead of the ghost re-aiming perfectly every frame.
    public float directChaseSmoothTime = 0.12f;
    // How far the ghost can "see" the player (horizontal distance) before it starts chasing at all.
    public float visionRange = 10f;
    // Once the player leaves visionRange, the ghost keeps chasing from memory for this long before
    // actually giving up and wandering off — so briefly ducking out of range isn't an instant reprieve.
    public float chaseMemoryDuration = 3f;
    // Set true only for ghosts created by a CeilingGhost landing (see LevelBuilder.SpawnGroundGhostAt).
    // When one of these gives up the chase, it climbs back to the ceiling instead of wandering the
    // floor forever — mirrors how it got there in the first place.
    public bool fromCeiling;
    // As the player clears out pellets, ghosts get faster — up to this much extra speed
    // (as a fraction of moveSpeed) once every pellet is gone. Kept low enough that a fully
    // charged sprint can still outrun a berserk ghost.
    public float maxBerserkSpeedBoost = 0.5f;

    public Renderer bodyRenderer;
    public Color normalColor = Color.red;
    public Color vulnerableColor = new Color(0.2f, 0.4f, 1f);

    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    Vector2Int currentCell;
    Vector2Int moveDir = Vector2Int.zero;
    Vector3 targetWorldPos;
    Transform player;
    bool justTeleported;
    bool wasInPlayerCell;
    Vector3 directChaseVelocity;
    float lastSeenPlayerTime = -999f;

    bool HasRecentlySeenPlayer => Time.time - lastSeenPlayerTime <= chaseMemoryDuration;

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart -= HandlePowerModeStart;
            GameManager.Instance.OnPowerModeEnd -= UpdateVisual;
        }
    }

    void Start()
    {
        currentCell = MazeGrid.WorldToCell(transform.position);
        targetWorldPos = transform.position;

        AcquirePlayerIfNeeded();
        // Otherwise a ghost spawned right next to the player would still wander for a moment before
        // its first Update() tick registers vision — PickNewDirection() runs before Update() ever does.
        if (player != null && HorizontalDistance(transform.position, player.position) <= visionRange)
            lastSeenPlayerTime = Time.time;
        PickNewDirection();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart += HandlePowerModeStart;
            GameManager.Instance.OnPowerModeEnd += UpdateVisual;
        }
        UpdateVisual();
    }

    // Without this, a ghost already mid-path toward the player wouldn't actually start fleeing
    // until it happened to reach its next cell and re-evaluate on its own — PickNewDirection() only
    // runs at specific trigger points, not every frame. Forcing it here makes every ghost flee the
    // instant the power pellet is eaten, not whenever they next happened to re-path anyway.
    void HandlePowerModeStart()
    {
        UpdateVisual();
        PickNewDirection();
    }

    // Defensive: if the player reference is ever missing or was pointing at a destroyed object
    // (e.g. scene reused across a domain reload, or Start() ran before the player existed),
    // this quietly repairs it instead of leaving the ghost permanently wandering forever.
    void AcquirePlayerIfNeeded()
    {
        if (player != null) return;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void UpdateVisual()
    {
        if (bodyRenderer == null) return;
        bool vulnerable = GameManager.Instance != null && GameManager.Instance.PowerModeActive;
        Color c = vulnerable ? vulnerableColor : normalColor;
        bodyRenderer.material.color = c;
        if (bodyRenderer.material.HasProperty("_EmissionColor"))
            bodyRenderer.material.SetColor("_EmissionColor", c * (vulnerable ? 1.2f : 0.6f));
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameManager.GameState.Playing)
            return;

        AcquirePlayerIfNeeded();

        if (player != null && HorizontalDistance(transform.position, player.position) <= visionRange)
            lastSeenPlayerTime = Time.time;

        bool vulnerable = GameManager.Instance.PowerModeActive;
        float berserk = GameManager.Instance.stage >= berserkStartStage
            ? 1f + GameManager.Instance.PelletProgress * maxBerserkSpeedBoost
            : 1f;
        float speed = moveSpeed * berserk * (vulnerable ? fleeSpeedMultiplier : 1f);

        // The grid path only ever aims at cell CENTERS. That's fine for travelling through the
        // maze, but it means a ghost arriving in the player's own cell would just camp on the
        // centerline forever if the player is hugging a wall a couple of units off to the side —
        // close enough to look right there, too far to ever trip catchRadius. Once we're in the
        // same cell as the player, drop the grid snapping and beeline for their exact position.
        bool inPlayerCell = !vulnerable && player != null
            && MazeGrid.WorldToCell(transform.position) == MazeGrid.WorldToCell(player.position);

        if (inPlayerCell)
        {
            if (!wasInPlayerCell) directChaseVelocity = Vector3.zero;
            Vector3 direct = new Vector3(player.position.x, transform.position.y, player.position.z);
            transform.position = Vector3.SmoothDamp(transform.position, direct, ref directChaseVelocity, directChaseSmoothTime, speed);
        }
        else
        {
            if (wasInPlayerCell)
            {
                // Player just left the cell we were closing in on — resync from wherever we
                // actually ended up (off-grid) and recompute a fresh path immediately.
                PickNewDirection();
            }

            transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetWorldPos) < 0.05f)
            {
                currentCell = MazeGrid.WorldToCell(targetWorldPos);
                PickNewDirection();
            }
        }
        wasInPlayerCell = inPlayerCell;

        CheckPlayerContact();
    }

    void CheckPlayerContact()
    {
        if (player == null) return;
        // Horizontal-only on purpose: the ghost's capsule is positioned by its center (tall now
        // that it's bigger than the player), so a full 3D distance would count that height gap
        // against catchRadius and make contact nearly impossible even when standing on the same
        // spot — which is exactly what was happening after the last size pass.
        float dist = HorizontalDistance(transform.position, player.position);
        if (dist > catchRadius)
        {
            justTeleported = false;
            return;
        }
        if (justTeleported) return;

        if (GameManager.Instance.PowerModeActive)
        {
            TeleportToRandomSpawn();
            justTeleported = true;
        }
        else
        {
            GameManager.Instance.PlayerCaughtByGhost();
        }
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    Vector2Int ComputeTargetCell(Vector2Int playerCell)
    {
        switch (personality)
        {
            case 1: // ambush: aim a few cells ahead of where the player is facing
            {
                Vector2Int dir = WorldDirToCell(player.forward);
                Vector2Int t = playerCell + dir * 4;
                return MazeGrid.IsWalkable(t.x, t.y) ? t : playerCell;
            }
            case 2: // flank: aim ahead and to the side, for a pincer approach
            {
                Vector2Int dir = WorldDirToCell(player.forward);
                Vector2Int perp = new Vector2Int(-dir.y, dir.x);
                Vector2Int t = playerCell + dir * 2 + perp * 3;
                return MazeGrid.IsWalkable(t.x, t.y) ? t : playerCell;
            }
            case 3: // shy: retreat to a scatter corner until the player gets close
            {
                float distToPlayer = Vector3.Distance(transform.position, player.position);
                if (distToPlayer > MazeGrid.cellSize * 8f && MazeGrid.IsWalkable(scatterCell.x, scatterCell.y))
                    return scatterCell;
                return playerCell;
            }
            default: // direct chase
                return playerCell;
        }
    }

    static Vector2Int WorldDirToCell(Vector3 worldDir)
    {
        if (Mathf.Abs(worldDir.x) > Mathf.Abs(worldDir.z))
            return new Vector2Int(worldDir.x > 0f ? 1 : -1, 0);
        return new Vector2Int(0, worldDir.z > 0f ? 1 : -1);
    }

    void PickNewDirection()
    {
        // Re-sync from the actual transform rather than trusting only the cached value —
        // cheap insurance against currentCell ever drifting out of sync with reality.
        currentCell = MazeGrid.WorldToCell(transform.position);

        if (player == null) { Wander(); return; }

        bool vulnerable = GameManager.Instance != null && GameManager.Instance.PowerModeActive;
        Vector2Int playerCell = MazeGrid.WorldToCell(player.position);

        if (vulnerable)
        {
            FleeFrom(playerCell);
            return;
        }

        if (!HasRecentlySeenPlayer)
        {
            if (fromCeiling)
            {
                ReturnToCeiling();
                return;
            }
            Wander();
            return;
        }

        Vector2Int targetCell = ComputeTargetCell(playerCell);
        List<Vector2Int> path = MazeGrid.FindPath(currentCell, targetCell);
        if (path == null || path.Count < 2)
            path = MazeGrid.FindPath(currentCell, playerCell);

        if (path != null && path.Count >= 2)
        {
            Vector2Int next = path[1];
            moveDir = next - currentCell;
            targetWorldPos = MazeGrid.CellToWorld(next.x, next.y);
            return;
        }

        Wander();
    }

    void FleeFrom(Vector2Int playerCell)
    {
        // allowReverse: true — fleeing very often means turning around and going back the way it
        // came, which the normal anti-U-turn rule (meant to keep chase/wander smooth) would
        // otherwise block, leaving the ghost with no real way to retreat in a narrow corridor.
        List<Vector2Int> options = ValidOptions(true);
        if (options.Count == 0) return;

        Vector2Int chosen = options[Random.Range(0, options.Count)];
        int best = -1;
        foreach (Vector2Int d in options)
        {
            Vector2Int next = currentCell + d;
            int dist = Mathf.Abs(next.x - playerCell.x) + Mathf.Abs(next.y - playerCell.y);
            if (dist > best) { best = dist; chosen = d; }
        }
        moveDir = chosen;
        Vector2Int targetCell = currentCell + chosen;
        targetWorldPos = MazeGrid.CellToWorld(targetCell.x, targetCell.y);
    }

    void Wander()
    {
        List<Vector2Int> options = ValidOptions();
        if (options.Count == 0) return;
        Vector2Int chosen = options[Random.Range(0, options.Count)];
        moveDir = chosen;
        Vector2Int targetCell = currentCell + chosen;
        targetWorldPos = MazeGrid.CellToWorld(targetCell.x, targetCell.y);
    }

    List<Vector2Int> ValidOptions(bool allowReverse = false)
    {
        List<Vector2Int> options = new List<Vector2Int>();
        foreach (Vector2Int d in Dirs)
        {
            Vector2Int next = currentCell + d;
            if (!MazeGrid.IsWalkable(next.x, next.y)) continue;
            if (!allowReverse && moveDir != Vector2Int.zero && d == -moveDir) continue;
            options.Add(d);
        }
        if (options.Count == 0)
        {
            Vector2Int rev = -moveDir;
            if (MazeGrid.IsWalkable(currentCell.x + rev.x, currentCell.y + rev.y))
                options.Add(rev);
        }
        return options;
    }

    // A ghost that dropped from the ceiling and then lost the player climbs back up instead of
    // wandering the floor forever, mirroring how it got down here in the first place.
    void ReturnToCeiling()
    {
        LevelBuilder lb = FindObjectOfType<LevelBuilder>();
        if (lb != null) lb.SpawnCeilingGhostAt(transform.position, normalColor);
        Destroy(gameObject);
    }

    void TeleportToRandomSpawn()
    {
        if (MazeGrid.openCells == null || MazeGrid.openCells.Count == 0) return;
        Vector3 pos = MazeGrid.openCells[Random.Range(0, MazeGrid.openCells.Count)];
        transform.position = new Vector3(pos.x, transform.position.y, pos.z);
        currentCell = MazeGrid.WorldToCell(pos);
        targetWorldPos = transform.position;
        moveDir = Vector2Int.zero;
        PickNewDirection();
    }
}
