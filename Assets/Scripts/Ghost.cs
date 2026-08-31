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
    // How long after Activate() this ghost ignores catch/teleport contact entirely. Exists because
    // CeilingGhost.LandAndBecomeGhost() spawns this component in with zero distance to the player
    // (it lands exactly on top of them) - without a grace window, the very next Update() saw
    // dist=0 <= catchRadius and caught the player before they had a single frame to react. A normal
    // stage-start spawn (already some distance away) is unaffected either way.
    public float catchGraceDuration = 0.4f;
    float catchGraceTimer;
    // Berserk only kicks in from this stage onward (see maxBerserkSpeedBoost below).
    public int berserkStartStage = 4;
    // Smoothing time for the close-quarters direct chase below — gives the ghost a bit of turning
    // inertia instead of a zero-turn-radius homing lock, so a well-timed sidestep in a dead end can
    // actually create a gap to slip through instead of the ghost re-aiming perfectly every frame.
    public float directChaseSmoothTime = 0.12f;
    // How fast the ghost visually turns to face the direction it's currently moving/chasing in
    // (degrees/sec). Independent of movement speed so a slow ghost still turns crisply.
    public float turnSpeed = 540f;
    // How far the ghost can "see" the player (horizontal distance) before it starts chasing at all.
    public float visionRange = 14f;
    // Once the player leaves visionRange, the ghost keeps chasing from memory for this long before
    // actually giving up and wandering off — so briefly ducking out of range isn't an instant reprieve.
    public float chaseMemoryDuration = 3f;
    // Set true only for the composite ceiling-ghost prefab once it lands (see CeilingGhost.LandAndBecomeGhost).
    // When one of these gives up the chase, it climbs back to the ceiling instead of wandering the
    // floor forever — mirrors how it got there in the first place.
    public bool fromCeiling;
    // Keeps the hurricane-kick spin going (around the model's own local up-axis) for as long as a
    // ceiling-dropped ghost is chasing on the ground, instead of the spin stopping the instant it
    // lands - applied to the visual model only, never to this transform, so it doesn't fight the
    // turn-to-face-movement rotation below.
    public float groundSpinSpeed = 900f;
    // World Y the model's lowest rendered point should sit at while ground-chasing (matches
    // LevelBuilder's floor top surface, which is always exactly y=0 regardless of stage size).
    public float groundFootTargetY = 0f;
    SkinnedMeshRenderer fromCeilingModelRenderer;
    // As the player clears out pellets, ghosts get faster — up to this much extra speed
    // (as a fraction of moveSpeed) once every pellet is gone. Kept low enough that a fully
    // charged sprint can still outrun a berserk ghost.
    public float maxBerserkSpeedBoost = 0.25f;

    // Ghosts closer together than this (horizontal distance) get gently pushed apart. Applied as a
    // cosmetic nudge AFTER the chase/path movement above, never by blocking or delaying it — an
    // earlier "yield to nearby ghosts" system worked the other way (skipping movement outright) and
    // ended up stalling ghosts mid-chase, which is why it was removed entirely (see PROJECT_NOTES.md).
    public float separationRadius = 1.1f;
    public float separationStrength = 2.5f;

    public Renderer bodyRenderer;
    public Color normalColor = Color.red;
    public Color vulnerableColor = new Color(0.2f, 0.4f, 1f);

    // Baked into the Ghost prefab in the editor (NormalModel_0..3 + ScaredModel children, one
    // per color) — swapped between on power mode instead of (or alongside) the plain color tint
    // below. modelIndex picks which NormalModel child is the active one for this ghost.
    public GameObject[] normalModelInstances;
    public GameObject scaredModelInstance;
    public int modelIndex;

    [Header("Audio")]
    // Per-personality-color siren, indexed to match LevelBuilder.ghostColors - lets the player
    // recognize and locate a specific ghost by ear before it's in view. Left empty on the
    // ceiling-ghost composite prefab, which uses CeilingGhost's own creep/hurricane sounds instead
    // (see the !fromCeiling guard in Activate()).
    public AudioSource sirenSource;
    public AudioClip[] sirenClipsByColor;
    // Power-mode flee sound, played on the same sirenSource in place of the color siren: the short
    // cowardRunClip plays once, then Update() below hands off to the looping cowardRunLoopClip for
    // the rest of power mode. Falls back to looping cowardRunLoopClip directly if cowardRunClip is
    // unset, and to leaving the color siren playing if neither is set.
    public AudioClip cowardRunClip;
    public AudioClip cowardRunLoopClip;
    // One-shot played at this ghost's position the moment it gets eaten during power mode.
    public AudioClip cowardEatClip;

    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    // Every currently-active (enabled) ground-chasing Ghost, for the separation nudge below. A
    // ceiling-ghost's composite Ghost component only joins this list once it lands and is enabled —
    // while it's still patrolling the ceiling as a CeilingGhost, this component is disabled and
    // correctly excluded.
    static readonly List<Ghost> activeGhosts = new List<Ghost>();

    Vector2Int currentCell;
    Vector2Int moveDir = Vector2Int.zero;
    Vector3 targetWorldPos;
    // MazeGrid.CellToWorld always returns y=0 (it only tracks the horizontal grid) — every grid
    // target below is re-anchored to this instead, so the ghost doesn't gradually sink to floor
    // level as Vector3.MoveTowards pulls its Y toward each cell-center target's y=0 over time.
    float restY;
    Transform player;
    bool justTeleported;
    bool wasInPlayerCell;
    Vector3 directChaseVelocity;
    float lastSeenPlayerTime = -999f;

    bool HasRecentlySeenPlayer => Time.time - lastSeenPlayerTime <= chaseMemoryDuration;

    void OnEnable()
    {
        if (!activeGhosts.Contains(this)) activeGhosts.Add(this);
    }

    void OnDisable()
    {
        activeGhosts.Remove(this);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart -= HandlePowerModeStart;
            GameManager.Instance.OnPowerModeEnd -= HandlePowerModeEnd;
        }
    }

void Start()
    {
        Activate();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPowerModeStart += HandlePowerModeStart;
            GameManager.Instance.OnPowerModeEnd += HandlePowerModeEnd;
        }
    }

    // (Re)initializes movement/vision state from the current position and picks a first direction.
    // Start() calls this once on a freshly spawned ghost. CeilingGhost.LandAndBecomeGhost() also
    // calls it directly on the shared composite object, since re-enabling this component doesn't
    // re-run Start() on a GameObject that has already run it once before (e.g. a ghost that already
    // landed here previously, climbed back up, and has now dropped again).
    public void Activate()
    {
        catchGraceTimer = catchGraceDuration;
        restY = transform.position.y;
        currentCell = MazeGrid.WorldToCell(transform.position);
        targetWorldPos = transform.position;
        moveDir = Vector2Int.zero;

        AcquirePlayerIfNeeded();
        // Otherwise a ghost spawned right next to the player would still wander for a moment before
        // its first Update() tick registers vision — PickNewDirection() runs before Update() ever does.
        if (player != null && HorizontalDistance(transform.position, player.position) <= visionRange)
            lastSeenPlayerTime = Time.time;
        PickNewDirection();
        UpdateVisual();

        if (!fromCeiling && sirenSource != null && sirenClipsByColor != null
            && modelIndex >= 0 && modelIndex < sirenClipsByColor.Length && sirenClipsByColor[modelIndex] != null)
        {
            sirenSource.clip = sirenClipsByColor[modelIndex];
            sirenSource.loop = true;
            sirenSource.Play();
        }
    }

    // Without this, a ghost already mid-path toward the player wouldn't actually start fleeing
    // until it happened to reach its next cell and re-evaluate on its own — PickNewDirection() only
    // runs at specific trigger points, not every frame. Forcing it here makes every ghost flee the
    // instant the power pellet is eaten, not whenever they next happened to re-path anyway.
    void HandlePowerModeStart()
    {
        UpdateVisual();
        PickNewDirection();

        if (!fromCeiling && sirenSource != null)
        {
            if (cowardRunClip != null)
            {
                sirenSource.clip = cowardRunClip;
                sirenSource.loop = false;
                sirenSource.Play();
            }
            else if (cowardRunLoopClip != null)
            {
                sirenSource.clip = cowardRunLoopClip;
                sirenSource.loop = true;
                sirenSource.Play();
            }
        }
    }

    // Swaps the flee sound back to this ghost's normal color siren once power mode ends (whether it
    // timed out or every ghost was eaten) — mirrors the siren setup in Activate().
    void HandlePowerModeEnd()
    {
        UpdateVisual();

        if (!fromCeiling && sirenSource != null && sirenClipsByColor != null
            && modelIndex >= 0 && modelIndex < sirenClipsByColor.Length && sirenClipsByColor[modelIndex] != null)
        {
            sirenSource.clip = sirenClipsByColor[modelIndex];
            sirenSource.loop = true;
            sirenSource.Play();
        }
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

    public void UpdateVisual()
    {
        // Disabled while this is a composite ceiling-ghost object hanging on the ceiling (CeilingGhost
        // owns the visual then) — without this guard, a power pellet eaten mid-patrol would toggle
        // this ghost's model children off via the OnPowerModeStart/OnPowerModeEnd subscriptions below,
        // even though this component isn't the one currently controlling the object.
        if (!enabled) return;

        bool vulnerable = GameManager.Instance != null && GameManager.Instance.PowerModeActive;

        if ((normalModelInstances != null && normalModelInstances.Length > 0) || scaredModelInstance != null)
        {
            // Real models take over entirely — swap which one is active instead of tinting colors.
            // If there's no scared variant (e.g. the ceiling-ghost monster model), keep showing the
            // normal model during power mode instead of hiding it with nothing to replace it —
            // otherwise the ghost goes fully invisible (while still very much alive) the moment
            // power mode starts.
            bool hasScaredModel = scaredModelInstance != null;
            if (normalModelInstances != null)
            {
                for (int i = 0; i < normalModelInstances.Length; i++)
                    if (normalModelInstances[i] != null)
                        normalModelInstances[i].SetActive(i == modelIndex && (!vulnerable || !hasScaredModel));
            }
            if (hasScaredModel) scaredModelInstance.SetActive(vulnerable);
            return;
        }

        if (bodyRenderer == null) return;
        Color c = vulnerable ? vulnerableColor : normalColor;
        bodyRenderer.material.color = c;
        if (bodyRenderer.material.HasProperty("_EmissionColor"))
            bodyRenderer.material.SetColor("_EmissionColor", c * (vulnerable ? 1.2f : 0.6f));
    }

void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameManager.GameState.Playing)
            return;

        if (catchGraceTimer > 0f) catchGraceTimer -= Time.deltaTime;

        AcquirePlayerIfNeeded();

        if (player != null && HorizontalDistance(transform.position, player.position) <= visionRange)
        {
            lastSeenPlayerTime = Time.time;
            GameManager.Instance.ReportPlayerSeen();
        }

        bool vulnerable = GameManager.Instance.PowerModeActive;

        // The short cowardRunClip started in HandlePowerModeStart has finished playing - hand off to
        // the looping cowardRunLoopClip for the remainder of power mode.
        if (!fromCeiling && vulnerable && sirenSource != null && cowardRunLoopClip != null
            && sirenSource.clip == cowardRunClip && !sirenSource.isPlaying)
        {
            sirenSource.clip = cowardRunLoopClip;
            sirenSource.loop = true;
            sirenSource.Play();
        }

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

        Vector3 faceDir;
        if (inPlayerCell)
        {
            if (!wasInPlayerCell) directChaseVelocity = Vector3.zero;
            Vector3 direct = new Vector3(player.position.x, transform.position.y, player.position.z);
            faceDir = direct - transform.position;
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

            faceDir = targetWorldPos - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, speed * Time.deltaTime);

            if (Vector3.Distance(transform.position, targetWorldPos) < 0.05f)
            {
                currentCell = MazeGrid.WorldToCell(targetWorldPos);
                PickNewDirection();
            }
        }
        wasInPlayerCell = inPlayerCell;

        // Face whichever way we're actually heading this frame — chase target when beelining
        // through the player's own cell, otherwise the next grid cell — so the model visibly turns
        // to look where it's going instead of always facing its spawn direction.
        faceDir.y = 0f;
        if (faceDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        if (fromCeiling && normalModelInstances != null && modelIndex < normalModelInstances.Length
            && normalModelInstances[modelIndex] != null)
        {
            Transform model = normalModelInstances[modelIndex].transform;
            model.Rotate(Vector3.up, groundSpinSpeed * Time.deltaTime, Space.Self);

            // The Kick animation keeps playing (and looping) through the whole chase, and it
            // deforms this model's poor auto-rig by a different amount every frame depending on
            // the pose - a single fixed offset can't keep the feet on the floor (see
            // PROJECT_NOTES). Re-measuring the actual rendered bounds each frame and nudging the
            // model up/down to compensate works regardless of which pose it's currently mangled
            // into. One frame of lag (this reads bounds from the previous frame's pose) is
            // imperceptible at animation framerates.
            if (fromCeilingModelRenderer == null)
                fromCeilingModelRenderer = normalModelInstances[modelIndex].GetComponentInChildren<SkinnedMeshRenderer>();
            if (fromCeilingModelRenderer != null)
            {
                float footY = fromCeilingModelRenderer.bounds.min.y;
                model.position += Vector3.up * (groundFootTargetY - footY);
            }
        }

        SeparateFromOtherGhosts();
        CheckPlayerContact();
    }

    // Gently pushes this ghost away from other ghosts standing too close, so a cluster (e.g. several
    // converging on the player at once) visibly spreads out instead of stacking on the same spot.
    // Purely cosmetic and additive on top of whatever position the chase/path logic above already
    // picked — it never skips or delays a ghost's own movement (that's what the old, removed
    // yield-based system got wrong; see PROJECT_NOTES.md).
    void SeparateFromOtherGhosts()
    {
        Vector3 push = Vector3.zero;
        for (int i = 0; i < activeGhosts.Count; i++)
        {
            Ghost other = activeGhosts[i];
            if (other == this) continue;

            Vector3 delta = transform.position - other.transform.position;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist >= separationRadius) continue;

            Vector3 dir;
            if (dist > 0.001f)
            {
                dir = delta / dist;
            }
            else
            {
                Vector2 r = Random.insideUnitCircle.normalized;
                dir = new Vector3(r.x, 0f, r.y);
            }
            push += dir * (1f - dist / separationRadius);
        }
        if (push.sqrMagnitude > 0.0001f)
            transform.position += push * separationStrength * Time.deltaTime;
    }

    void CheckPlayerContact()
    {
        if (player == null) return;
        if (catchGraceTimer > 0f) return;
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
            Vector3 nextWorld = MazeGrid.CellToWorld(next.x, next.y);
            targetWorldPos = new Vector3(nextWorld.x, restY, nextWorld.z);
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
        Vector3 fleeWorld = MazeGrid.CellToWorld(targetCell.x, targetCell.y);
        targetWorldPos = new Vector3(fleeWorld.x, restY, fleeWorld.z);
    }

    void Wander()
    {
        List<Vector2Int> options = ValidOptions();
        if (options.Count == 0) return;
        Vector2Int chosen = options[Random.Range(0, options.Count)];
        moveDir = chosen;
        Vector2Int targetCell = currentCell + chosen;
        Vector3 wanderWorld = MazeGrid.CellToWorld(targetCell.x, targetCell.y);
        targetWorldPos = new Vector3(wanderWorld.x, restY, wanderWorld.z);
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
    // wandering the floor forever, mirroring how it got down here in the first place. The composite
    // prefab keeps the same GameObject the whole time — this just hands control back to the
    // CeilingGhost component that's been sitting disabled since it landed.
    void ReturnToCeiling()
    {
        CeilingGhost cg = GetComponent<CeilingGhost>();
        LevelBuilder lb = FindObjectOfType<LevelBuilder>();
        float ceilingHeight = lb != null ? lb.wallHeight : 3.5f;

        enabled = false; // stop ground-chase logic; CeilingGhost takes back over
        transform.rotation = Quaternion.Euler(180f, 0f, 0f); // hang upside-down again while patrolling
        // Undo the continuous ground-chase spin/foot-grounding so it doesn't climb back up still
        // visibly tilted or displaced - CeilingGhost.InitRising() below restores the actual
        // patrol-calibrated local position; this only needs to drop the stale renderer cache.
        if (normalModelInstances != null && modelIndex < normalModelInstances.Length && normalModelInstances[modelIndex] != null)
            normalModelInstances[modelIndex].transform.localRotation = Quaternion.identity;
        fromCeilingModelRenderer = null;
        cg.color = normalColor;
        if (cg.animator != null) cg.animator.enabled = true; // re-enable so Crawl (set below) actually plays
        cg.StopSiren(); // stop the ground-chase hurricane loop
        cg.enabled = true;
        cg.InitRising(ceilingHeight); // also resets the Animator back to Crawl, and resumes the creep loop
    }

    void TeleportToRandomSpawn()
    {
        if (cowardEatClip != null) AudioSource.PlayClipAtPoint(cowardEatClip, transform.position);
        if (MazeGrid.openCells == null || MazeGrid.openCells.Count == 0) return;
        Vector3 pos = MazeGrid.openCells[Random.Range(0, MazeGrid.openCells.Count)];
        transform.position = new Vector3(pos.x, restY, pos.z);
        currentCell = MazeGrid.WorldToCell(pos);
        targetWorldPos = transform.position;
        moveDir = Vector2Int.zero;
        PickNewDirection();
    }
}
