using UnityEngine;

// A ghost that ignores maze walls completely, both while patrolling and while chasing - unlike
// Ghost.cs, which always moves along MazeGrid's walkable-cell graph. Kept as its own component
// instead of a flag on Ghost because every steering decision in Ghost.cs (PickNewDirection, Wander,
// FleeFrom, the whole path-following Update loop) is built around that walkable grid; bypassing it
// would mean rewriting most of Ghost.cs's movement anyway, so a separate, much simpler component
// was less risky than threading a "canPassThroughWalls" special case through code that wasn't
// designed for it.
public class PhantomGhost : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float fleeSpeedMultiplier = 0.85f;
    // Mirrors Ghost.berserkStartStage/maxBerserkSpeedBoost - kept as its own copy rather than a
    // shared constant since PhantomGhost intentionally doesn't share any other tuning with Ghost.
    public int berserkStartStage = 4;
    public float maxBerserkSpeedBoost = 0.25f;
    public float catchRadius = 0.9f;
    // Same purpose as Ghost.catchGraceDuration: a spawn that lands with ~0 distance to the player
    // (or a player that walks into a spawn point) gets a moment to react instead of an instant catch.
    public float catchGraceDuration = 0.4f;
    float catchGraceTimer;

    // How fast the ghost visually turns to face its current heading (deg/sec).
    public float turnSpeed = 540f;
    // How far the ghost can "see" the player (horizontal distance) before it starts chasing.
    public float visionRange = 14f;
    // Once the player leaves visionRange, keep chasing from memory this long before giving up.
    public float chaseMemoryDuration = 3f;

    // How often (seconds) an aimlessly wandering phantom rolls a fresh random heading. Short enough
    // that it still looks alive, long enough that it doesn't visibly jitter between directions.
    public float wanderRedirectInterval = 2.5f;
    float wanderRedirectTimer;
    // How strongly each new wander heading leans toward the player's current position (0 = fully
    // random like before, 1 = wander would be indistinguishable from chase). Kept low - see
    // PickRandomDirection.
    [Range(0f, 1f)]
    public float wanderPlayerBias = 0.3f;

    // World-space rectangle (XZ) the phantom wanders/chases/flees within. It ignores every interior
    // wall on purpose, but still needs an edge to bounce off of instead of drifting out past the
    // maze's outer boundary into the void - set once per stage by LevelBuilder.SpawnPhantomGhosts,
    // since the maze footprint is a different size every stage.
    public Vector2 minBounds;
    public Vector2 maxBounds;

    [Header("Audio")]
    public AudioSource sirenSource;
    public AudioClip hoverClip; // looping, plays continuously while active (wander and chase alike)
    // Power-mode flee sound, played on sirenSource in place of hoverClip: cowardRunClip plays once,
    // then Update() below hands off to the looping cowardRunLoopClip for the rest of power mode.
    // Falls back to looping cowardRunLoopClip directly if cowardRunClip is unset.
    public AudioClip cowardRunClip;
    public AudioClip cowardRunLoopClip;
    public AudioClip cowardEatClip; // one-shot, played at this ghost's position when it's eaten

    Vector3 moveDir;
    float restY;
    Transform player;
    bool justTeleported;
    bool wasVulnerable;
    float lastSeenPlayerTime = -999f;

    // Stuck recovery: moveDir always points somewhere the phantom "wants" to go, but a shallow
    // angle against the outer bounds can have BounceOffBounds flip it back and forth every frame
    // (especially while chasing, which recomputes moveDir fresh each frame regardless of the
    // previous flip) - net displacement near zero, which visibly reads as frozen in a wall corner
    // until the player's position happens to change the geometry enough to break the loop. Checked
    // periodically (not every frame) so normal per-frame jitter doesn't false-positive.
    public float stuckCheckInterval = 0.4f;
    public float stuckDistanceThreshold = 0.3f;
    float stuckCheckTimer;
    Vector3 stuckCheckPos;

    bool HasRecentlySeenPlayer => Time.time - lastSeenPlayerTime <= chaseMemoryDuration;

    void Start()
    {
        Activate();
    }

    public void Activate()
    {
        catchGraceTimer = catchGraceDuration;
        restY = transform.position.y;
        stuckCheckTimer = 0f;
        stuckCheckPos = transform.position;
        AcquirePlayerIfNeeded();
        PickRandomDirection();

        if (sirenSource != null && hoverClip != null)
        {
            sirenSource.clip = hoverClip;
            sirenSource.loop = true;
            sirenSource.Play();
        }
    }

    // Defensive, mirrors Ghost.cs: repairs a missing/destroyed player reference instead of leaving
    // the phantom wandering forever.
    void AcquirePlayerIfNeeded()
    {
        if (player != null) return;
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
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
        UpdateFleeAudio(vulnerable);

        float berserk = GameManager.Instance.stage >= berserkStartStage
            ? 1f + GameManager.Instance.PelletProgress * maxBerserkSpeedBoost
            : 1f;
        float speed = moveSpeed * berserk * (vulnerable ? fleeSpeedMultiplier : 1f);

        if (vulnerable)
        {
            // Flee straight away from the player - no pathfinding needed since walls aren't an
            // obstacle in either direction anyway.
            Vector3 away = player != null ? transform.position - player.position : moveDir;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) moveDir = away.normalized;
        }
        else if (HasRecentlySeenPlayer && player != null)
        {
            // The whole point of this ghost: a dead-straight line at the player, through anything
            // in between.
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.0001f) moveDir = toPlayer.normalized;
        }
        else
        {
            wanderRedirectTimer -= Time.deltaTime;
            if (wanderRedirectTimer <= 0f) PickRandomDirection();
        }

        transform.position += moveDir * speed * Time.deltaTime;
        BounceOffBounds();
        // MoveTowards/+= above only ever touches X/Z - re-pin Y every frame so it can't drift.
        transform.position = new Vector3(transform.position.x, restY, transform.position.z);

        CheckStuck();

        if (moveDir.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        CheckPlayerContact();
    }

    // PhantomGhost doesn't subscribe to GameManager's OnPowerModeStart/End events (Ghost.cs does),
    // so the vulnerable-state transition is edge-detected here each frame instead.
    void UpdateFleeAudio(bool vulnerable)
    {
        if (sirenSource == null) return;

        if (vulnerable && !wasVulnerable)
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
        else if (!vulnerable && wasVulnerable && hoverClip != null)
        {
            sirenSource.clip = hoverClip;
            sirenSource.loop = true;
            sirenSource.Play();
        }
        else if (vulnerable && cowardRunLoopClip != null
            && sirenSource.clip == cowardRunClip && !sirenSource.isPlaying)
        {
            // The short cowardRunClip finished - hand off to the looping cowardRunLoopClip.
            sirenSource.clip = cowardRunLoopClip;
            sirenSource.loop = true;
            sirenSource.Play();
        }

        wasVulnerable = vulnerable;
    }

    void PickRandomDirection()
    {
        Vector2 r = Random.insideUnitCircle.normalized;
        Vector3 dir = new Vector3(r.x, 0f, r.y);

        // Blend in a little pull toward the player even though wander only runs when the player
        // hasn't been "seen" recently (see HasRecentlySeenPlayer) - purely random wander on a big,
        // elongated stage can cross the whole map without ever passing near the player. Weak on
        // purpose (see wanderPlayerBias) so it still reads as wandering, not chasing.
        if (player != null && wanderPlayerBias > 0f)
        {
            Vector3 towardPlayer = player.position - transform.position;
            towardPlayer.y = 0f;
            if (towardPlayer.sqrMagnitude > 0.0001f)
            {
                Vector3 blended = Vector3.Lerp(dir, towardPlayer.normalized, wanderPlayerBias);
                if (blended.sqrMagnitude > 0.0001f) dir = blended.normalized;
            }
        }

        moveDir = dir;
        wanderRedirectTimer = wanderRedirectInterval;
    }

    // Reflects off minBounds/maxBounds like a ball off a wall, since the phantom otherwise has no
    // concept of "outside the maze" - it never checks individual wall colliders.
    void BounceOffBounds()
    {
        Vector3 pos = transform.position;
        if (pos.x < minBounds.x) { pos.x = minBounds.x; moveDir.x = Mathf.Abs(moveDir.x); }
        else if (pos.x > maxBounds.x) { pos.x = maxBounds.x; moveDir.x = -Mathf.Abs(moveDir.x); }
        if (pos.z < minBounds.y) { pos.z = minBounds.y; moveDir.z = Mathf.Abs(moveDir.z); }
        else if (pos.z > maxBounds.y) { pos.z = maxBounds.y; moveDir.z = -Mathf.Abs(moveDir.z); }
        transform.position = pos;
    }

    // See stuckCheckInterval's field comment. Sidesteps whatever's pinning it (a perpendicular
    // shove, since that's guaranteed to move it off the current line no matter what's causing the
    // pin) and rerolls a fresh heading, rather than trying to diagnose the exact geometry.
    void CheckStuck()
    {
        stuckCheckTimer += Time.deltaTime;
        if (stuckCheckTimer < stuckCheckInterval) return;
        stuckCheckTimer = 0f;

        if (HorizontalDistance(transform.position, stuckCheckPos) < stuckDistanceThreshold)
        {
            Vector3 perp = new Vector3(-moveDir.z, 0f, moveDir.x);
            transform.position += perp.normalized * stuckDistanceThreshold * 2f;
            BounceOffBounds();
            transform.position = new Vector3(transform.position.x, restY, transform.position.z);
            PickRandomDirection();
        }

        stuckCheckPos = transform.position;
    }

    void CheckPlayerContact()
    {
        if (player == null) return;
        if (catchGraceTimer > 0f) return;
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

    void TeleportToRandomSpawn()
    {
        if (cowardEatClip != null) AudioSource.PlayClipAtPoint(cowardEatClip, transform.position);
        if (MazeGrid.openCells == null || MazeGrid.openCells.Count == 0) return;
        Vector3 pos = MazeGrid.openCells[Random.Range(0, MazeGrid.openCells.Count)];
        transform.position = new Vector3(pos.x, restY, pos.z);
        PickRandomDirection();
    }
}
