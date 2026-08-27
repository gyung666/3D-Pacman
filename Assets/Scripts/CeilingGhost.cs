using System.Collections.Generic;
using UnityEngine;

// Patrols along the ceiling grid. Once it gets a clear line of sight to the player within range,
// it drops straight down onto them and turns into a normal ground-chasing Ghost.
public class CeilingGhost : MonoBehaviour
{
    public float patrolSpeed = 3f;
    public float dropDuration = 0.5f;
    public float ceilingClearance = 0.6f;
    public float groundHeight = 1f;
    // The visual model's local position is authored/calibrated for the ceiling-hanging patrol pose
    // (see PROJECT_NOTES - it was tuned by measuring the model's actual bounds while hanging).
    // Ghost.cs temporarily overrides this every frame during the ground chase (to keep the feet
    // pinned to the floor despite the Kick animation's varying deformation) - this is what that
    // override gets reset back to once it climbs back to the ceiling.
    Vector3 patrolModelLocalPosition;
    // How fast the model visually turns to face its crawl direction (degrees/sec) — same idea as
    // Ghost.turnSpeed, just also accounting for this thing hanging upside-down on the ceiling.
    public float turnSpeed = 540f;
    // Spin rate while falling (degrees/sec) — at the default dropDuration=0.5s this is 3 full spins,
    // so it visibly reads as a spinning hurricane kick rather than a single held kick pose.
    public float dropSpinSpeed = 2160f;
    // Public (and so serialized) on purpose: this used to be a private field set only via Init() at
    // spawn time, which meant it silently reset to 0 (dropping the ghost to the floor) whenever Play
    // mode reused an already-generated maze from the scene instead of spawning it fresh.
    public float wallHeight = 3.5f;

    public Renderer bodyRenderer;
    public Color color = new Color(0.35f, 0.05f, 0.55f);

    // Assigned by LevelBuilder.AttachVisualModel when a real ceiling-ghost model is configured.
    public GameObject visualModelInstance;

    // Shared with the composite Ghost component on this same object (same AudioSource, assigned to
    // both fields in the prefab) - only one of {creep, hurricane} ever plays at a time, so there's
    // no need for two separate sources. Creep = default ceiling patrol; Ghost.cs switches this same
    // source to the hurricane-kick clip once it lands and takes over (see LandAndBecomeGhost below).
    public AudioSource sirenSource;
    public AudioClip creepClip;
    public AudioClip hurricaneClip;

    // Drives the Crawl/Kick blend on visualModelInstance's Animator (RivetedMetalMonster controller,
    // "Attacking" bool). Shared with the Ghost component on this same object, which keeps it true
    // for the whole ground chase and flips it back off in Ghost.ReturnToCeiling().
    public Animator animator;

    enum Phase { Patrol, Dropping, Rising, Done }
    Phase phase = Phase.Patrol;

    static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

    Vector2Int currentCell;
    Vector2Int moveDir;
    Vector3 targetWorldPos;
    Transform player;
    float dropTimer;
    Vector3 dropStartPos;

    float CeilingY => wallHeight - ceilingClearance;

    public void Init(float ceilingHeight)
    {
        wallHeight = ceilingHeight;
    }

    // Used when a ghost that dropped from here gives up the chase and climbs back up, instead of
    // the normal stage-start spawn. Called right after Instantiate(), which runs before this
    // object's own Start() — Start() checks for Phase.Rising and leaves this setup alone.
    public void InitRising(float ceilingHeight)
    {
        wallHeight = ceilingHeight;
        phase = Phase.Rising;
        dropTimer = 0f;
        dropStartPos = transform.position;
        targetWorldPos = new Vector3(transform.position.x, CeilingY, transform.position.z);
        if (animator != null) animator.SetBool("Attacking", false); // back to crawling once it's climbing back up
        // Undo the ground-chase drop/freeze so it hangs correctly calibrated again once patrolling.
        if (visualModelInstance != null) visualModelInstance.transform.localPosition = patrolModelLocalPosition;
        PlayCreep();
    }

    void PlayCreep()
    {
        if (sirenSource == null || creepClip == null) return;
        sirenSource.clip = creepClip;
        sirenSource.loop = true;
        sirenSource.Play();
    }

    public void StopSiren()
    {
        if (sirenSource != null) sirenSource.Stop();
    }

    void Start()
    {
        if (visualModelInstance != null) patrolModelLocalPosition = visualModelInstance.transform.localPosition;
        AcquirePlayerIfNeeded();
        if (animator != null) animator.SetBool("Attacking", false); // spawns patrolling, not attacking
        PlayCreep();
        if (phase == Phase.Rising) return; // InitRising() already set up currentCell/targetWorldPos

        currentCell = MazeGrid.WorldToCell(transform.position);
        targetWorldPos = transform.position;
        PickWanderDirection();
    }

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
        if (phase == Phase.Done) return;
        AcquirePlayerIfNeeded();
        if (player == null) return;

        if (phase == Phase.Patrol)
        {
            float berserk = GameManager.Instance.stage >= 4
                ? 1f + GameManager.Instance.PelletProgress * 0.6f
                : 1f;
            transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, patrolSpeed * berserk * Time.deltaTime);
            FaceDirection(targetWorldPos - transform.position);
            if (Vector3.Distance(transform.position, targetWorldPos) < 0.05f)
            {
                currentCell = MazeGrid.WorldToCell(targetWorldPos);
                PickWanderDirection();
            }

            // Don't drop onto a player who's currently powered up — they'd just flee the instant
            // this ghost landed and became a ground Ghost, so there's no point giving up the height.
            if (!GameManager.Instance.PowerModeActive && IsAlignedAbovePlayer())
                StartDrop();
        }
        else if (phase == Phase.Dropping)
        {
            dropTimer += Time.deltaTime;
            float t = Mathf.Clamp01(dropTimer / dropDuration);
            Vector3 dropEndPos = new Vector3(player.position.x, groundHeight, player.position.z);
            transform.position = Vector3.Lerp(dropStartPos, dropEndPos, t);
            // Spin around the vertical axis while falling — a real hurricane kick, not just a held
            // kick pose. LandAndBecomeGhost() snaps rotation back to upright the moment it lands, so
            // there's no need to un-spin or settle on any particular facing first.
            transform.Rotate(Vector3.up, dropSpinSpeed * Time.deltaTime, Space.World);
            if (t >= 1f) LandAndBecomeGhost();
        }
        else if (phase == Phase.Rising)
        {
            dropTimer += Time.deltaTime;
            float t = Mathf.Clamp01(dropTimer / dropDuration);
            transform.position = Vector3.Lerp(dropStartPos, targetWorldPos, t);
            if (t >= 1f)
            {
                phase = Phase.Patrol;
                currentCell = MazeGrid.WorldToCell(transform.position);
                PickWanderDirection();
            }
        }
    }

    // Turns to face the given horizontal direction while keeping the upside-down "belly against the
    // ceiling" hang — that's just LookRotation with "up" pointing at world-down instead of world-up,
    // rather than the usual flip-then-yaw composition.
    void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.down);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
    }

    bool IsAlignedAbovePlayer()
    {
        // Cell-based rather than a raw distance check: a distance threshold missed players who
        // hugged a wall away from the corridor centerline, the same issue the ground Ghost had.
        // Being anywhere in the same overhead cell as the player counts as "found them".
        return MazeGrid.WorldToCell(transform.position) == MazeGrid.WorldToCell(player.position);
    }

    void StartDrop()
    {
        phase = Phase.Dropping;
        dropTimer = 0f;
        dropStartPos = transform.position;
        // Flip right-side up immediately, instead of spinning the world-Y axis while still hanging
        // upside-down from the ceiling-crawl pose — that combination reads as tumbling backwards
        // rather than a clean spinning kick.
        transform.rotation = Quaternion.identity;
        if (animator != null) animator.SetBool("Attacking", true); // hurricane-kick down onto the player
        StopSiren();
    }

// The composite prefab carries both this script and a (normally disabled) Ghost script sharing
    // the same visual model — landing just hands control from one to the other on the same
    // GameObject instead of destroying this and spawning a plain colored Ghost elsewhere.
    void LandAndBecomeGhost()
    {
        phase = Phase.Done;
        transform.rotation = Quaternion.identity; // stand upright instead of hanging upside-down
        if (visualModelInstance != null) visualModelInstance.transform.localRotation = Quaternion.identity;

        // The Kick clip keeps playing (and looping) through the whole ground chase - it badly
        // deforms this model's poor Mixamo auto-rig (same root cause as the old Crawl-on-ceiling
        // stretching bug, see PROJECT_NOTES), stretching the mesh by a different amount every
        // frame depending on the pose. A single fixed vertical offset can't compensate for that -
        // Ghost.cs re-measures the model's actual rendered bounds every frame instead and keeps its
        // feet pinned to the floor regardless of how the animation is currently deforming it.

        Ghost ghost = GetComponent<Ghost>();
        LevelBuilder lb = FindObjectOfType<LevelBuilder>();
        ghost.personality = 0; // fell right on top of the player — go straight for them
        ghost.normalColor = color;
        if (lb != null) ghost.scatterCell = lb.PlayerSpawnCell;
        ghost.fromCeiling = true; // if it loses the player, it climbs back up instead of wandering

        if (sirenSource != null && hurricaneClip != null)
        {
            sirenSource.clip = hurricaneClip;
            sirenSource.loop = true;
            sirenSource.Play();
        }

        enabled = false; // stop ceiling-patrol logic; Ghost takes over from here
        ghost.enabled = true;
        ghost.Activate();
    }

    // Directions that move closer to the player's current cell get this many extra tickets in the
    // weighted pick below (see PickWanderDirection) - a pure coin-flip wander practically never
    // crosses paths with the player on a maze this size, especially with only one of these per
    // stage at low stage numbers. Weighted rather than deterministic so it still reads as
    // "wandering", not "actively hunting" (that's what the drop-trigger distance check is for).
    const int TowardPlayerWeight = 3;

    void PickWanderDirection()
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
        if (options.Count == 0) return;

        Vector2Int playerCell = player != null ? MazeGrid.WorldToCell(player.position) : currentCell;
        int startDist = Mathf.Abs(currentCell.x - playerCell.x) + Mathf.Abs(currentCell.y - playerCell.y);

        List<Vector2Int> weighted = new List<Vector2Int>();
        foreach (Vector2Int d in options)
        {
            Vector2Int next = currentCell + d;
            int nextDist = Mathf.Abs(next.x - playerCell.x) + Mathf.Abs(next.y - playerCell.y);
            int weight = nextDist < startDist ? TowardPlayerWeight : 1;
            for (int i = 0; i < weight; i++) weighted.Add(d);
        }

        moveDir = weighted[Random.Range(0, weighted.Count)];
        Vector2Int targetCell = currentCell + moveDir;
        Vector3 world = MazeGrid.CellToWorld(targetCell.x, targetCell.y);
        targetWorldPos = new Vector3(world.x, CeilingY, world.z);
    }
}
