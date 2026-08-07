using System.Collections.Generic;
using UnityEngine;

public class Ghost : MonoBehaviour
{
    // Personality (classic Pac-Man style): 0 = direct chase, 1 = ambush ahead of player,
    // 2 = flank from the side, 3 = scatter to a corner until player is close, then chase.
    public int personality;
    public Vector2Int scatterCell;

    public float moveSpeed = 3.5f;
    public float fleeSpeedMultiplier = 0.85f;
    public float catchRadius = 0.9f;
    // Smoothing time for the close-quarters direct chase below — gives the ghost a bit of turning
    // inertia instead of a zero-turn-radius homing lock, so a well-timed sidestep in a dead end can
    // actually create a gap to slip through instead of the ghost re-aiming perfectly every frame.
    public float directChaseSmoothTime = 0.12f;
    // Effectively "never gives up" at any maze size we generate.
    public float loseInterestDistance = 1000f;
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

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart -= UpdateVisual;
            GameManager.Instance.OnPowerModeEnd -= UpdateVisual;
        }
    }

    void Start()
    {
        currentCell = MazeGrid.WorldToCell(transform.position);
        targetWorldPos = transform.position;

        AcquirePlayerIfNeeded();
        PickNewDirection();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart += UpdateVisual;
            GameManager.Instance.OnPowerModeEnd += UpdateVisual;
        }
        UpdateVisual();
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

        bool vulnerable = GameManager.Instance.PowerModeActive;
        float berserk = 1f + GameManager.Instance.PelletProgress * maxBerserkSpeedBoost;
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

        float distToPlayer = Vector3.Distance(transform.position, player.position);
        if (distToPlayer > loseInterestDistance)
        {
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
        List<Vector2Int> options = ValidOptions();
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

    List<Vector2Int> ValidOptions()
    {
        List<Vector2Int> options = new List<Vector2Int>();
        foreach (Vector2Int d in Dirs)
        {
            Vector2Int next = currentCell + d;
            if (!MazeGrid.IsWalkable(next.x, next.y)) continue;
            if (moveDir != Vector2Int.zero && d == -moveDir) continue;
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
