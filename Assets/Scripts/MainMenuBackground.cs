using System.Collections.Generic;
using UnityEngine;

// Builds the little "chase" diorama that plays behind the main menu UI: a small maze (same
// generator style + neon materials as the real game, so the background reads as "more of this
// game" instead of a bare hallway floating in empty space) with one guaranteed straight-through
// lane running down it. A Player and a Ghost prefab instance run back and forth along that lane
// acting out a looping story - ghost chases player to the far end, player reaches a power pellet
// there and the chase reverses (ghost goes scared and flees, player gives chase), and once they
// reach the near end the ghost recovers and the whole thing repeats.
public class MainMenuBackground : MonoBehaviour
{
    // Off by default - the user builds/places the background hallway and actors by hand in the
    // editor now, so Awake() must not generate anything and overwrite that on every Play.
    public bool autoGenerate = false;
    // Independent of autoGenerate - this only controls whether the chase actually moves each
    // frame, not whether the maze/actors get rebuilt. Without this split, turning autoGenerate off
    // to freeze a hand-arranged layout also silently froze Player/Ghost in place (Update() was
    // gated on the same flag), which is exactly the "안 움직인다" bug this field exists to fix.
    public bool animateChase = true;

    [Header("Prefabs (reuses the real gameplay prefabs, not menu-only art)")]
    public GameObject playerPrefab;
    public GameObject ghostPrefab;

    [Header("Neon textures (same assets LevelBuilder uses, for a consistent look)")]
    public Texture2D wallTexture;
    public Texture2D floorTexture;
    // Off by default: the menu camera looks down at the maze from above (quarter view), and a
    // ceiling would just block that view.
    public bool includeCeiling = false;
    public Texture2D ceilingTexture;

    [Header("Maze shape (same recursive-backtracker style as LevelBuilder, just smaller)")]
    // Rooms, not grid cells - matches LevelBuilder's convention. The generated grid ends up
    // (roomsX*2+1) x (roomsZ*2+1) cells, cellSize apart.
    public int roomsX = 3;
    public int roomsZ = 5;
    public float cellSize = 4f;
    // Deliberately lower than the real game's 3.5 - this is a decorative background viewed from a
    // steep angle, and shorter walls occlude the chasing Player/Ghost far less at that angle.
    public float wallHeight = 2.2f;
    // Which room COLUMN (not grid index) is forced fully open its whole length, so the chase
    // always has a clean straight lane to run along no matter what the maze rolls elsewhere.
    // Defaults to the middle column. Clamped into range in Awake().
    public int chaseRoomColumn = -1;
    // A bare recursive-backtracker maze is a spanning tree - almost everything is a dead end,
    // which reads as "walled off" rather than "a maze" at this small a size. This punches extra
    // loop connections between adjacent rooms well beyond LevelBuilder's sparse ~1/12 ratio (that
    // ratio only looks fine on LevelBuilder's much bigger real mazes), so paths actually connect
    // up visibly. 1.0 = try to open every possible extra connection once.
    public float loopOpenRatio = 0.6f;
    // The outer boundary ring is never touched by the room-carving above (it's always solid),
    // which on a small maze reads as a sealed box from outside. Punches a few holes straight
    // through it into whatever room sits just inside, so paths visibly run off past the edge of
    // the visible area instead of dead-ending right at the border.
    public int boundaryOpenings = 5;

    [Header("Chase loop")]
    // World Z the chase runs back and forth between, in world units inset from the maze's own
    // edges (computed in Awake from roomsZ/cellSize - see SetupChaseLane).
    public float pathMin;
    public float pathMax;
    public float leaderSpeed = 2.6f;
    // Max gap between chaser and fleer at the middle of the lane. Eased down to exactly 0 as
    // either one nears pathMin/pathMax (see GapAt) - that's what makes the chase-reversal at each
    // end look seamless instead of snapping: both actors are already standing on top of each
    // other the instant the roles swap, so nothing visibly jumps.
    public float chaseGap = 3.2f;
    public float gapEaseDistance = 4f;
    public float bobHeight = 0.06f;
    public float bobSpeed = 3f;
    // Small side-to-side weave layered on top of each actor's own fixed lateral lane - the fixed
    // lanes are what actually keep them visually apart from a near-overhead camera angle; the sine
    // wiggle on top just keeps it from looking like they're glued to rails.
    public float weaveAmount = 0.3f;
    public float weaveSpeed = 1.1f;
    public float playerLane = 0.6f;
    public float ghostLane = -0.6f;
    // Root Y for each, matching their real in-game resting heights (LevelBuilder.SpawnPlayer /
    // GhostRestY) so they look exactly like they do in actual gameplay, just standing still-ish.
    public float playerRestY = 1f;
    public float ghostRestY = 1.3f;

    int width, depth;
    bool[,] isWall;
    float laneWorldX;

    GameObject playerInstance;
    GameObject ghostInstance;
    Ghost ghostComponent;
    GameObject pelletInstance;

    float leaderZ;
    // true = ghost chasing player toward pathMax (normal chase); false = player chasing a scared
    // ghost back toward pathMin (reverse chase, after the pellet at pathMax gets "eaten").
    bool ghostIsChasing = true;

    void Awake()
    {
        if (autoGenerate)
        {
            Generate();
        }
        else
        {
            // Structure is already sitting in the scene (hand-arranged, or left over from a prior
            // "Generate Now" preview) - don't touch it, just find it. playerInstance/ghostInstance/
            // pelletInstance/laneWorldX/leaderZ are all plain (non-serialized) fields, so without
            // this they'd all be null/0 on every fresh Play even though the actual GameObjects and
            // maze geometry are still sitting right there in the hierarchy.
            ReacquireExisting();
        }
    }

    void ReacquireExisting()
    {
        Transform p = transform.Find("MenuPlayer");
        if (p != null)
        {
            playerInstance = p.gameObject;
            // fpc.enabled/cc.enabled were already saved disabled the last time SpawnActors() ran
            // with autoGenerate on, but FirstPersonController.Awake() creates a fresh (enabled)
            // AudioListener from scratch every single Play regardless of that saved state - so this
            // needs re-stripping every time too, not just right after a fresh Instantiate.
            StripDecorativePlayerComponents(playerInstance);
        }

        Transform g = transform.Find("MenuGhost");
        if (g != null)
        {
            ghostInstance = g.gameObject;
            ghostComponent = ghostInstance.GetComponent<Ghost>();
        }

        Transform pel = transform.Find("MenuPowerPellet");
        if (pel != null) pelletInstance = pel.gameObject;

        ComputeLaneMath();
        leaderZ = pathMin;
        ghostIsChasing = true;
        SetGhostScared(false);
        ApplyPositions();
    }

    // Runs the exact same generation Awake() does, but callable from the Inspector's "⋮" context
    // menu (or right-click on the component header) while NOT in Play mode - so repositioning the
    // camera to frame this can happen by just dragging it around in the Scene view / typing values
    // in its Inspector and looking at the Game view, instead of round-tripping through Play mode
    // (or worse, through someone telling Claude numbers to punch in) every time.
    [ContextMenu("Generate Now (Editor Preview)")]
    public void GenerateInEditor()
    {
        Generate();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    void Generate()
    {
        ClearGenerated();
        BuildMaze();
        ClearChaseLaneColumn();
        BuildGeometry();
        SpawnActors();
        SpawnPellet();
        leaderZ = pathMin;
        ghostIsChasing = true;
        SetGhostScared(false);
        ApplyPositions();
    }

    // Regenerating (whether via the context menu above, or Awake() running again after a domain
    // reload with autoGenerate left on) would otherwise pile up a second Floor/Walls/actor set on
    // top of whatever's already there instead of replacing it.
    void ClearGenerated()
    {
        string[] names = { "Floor", "Ceiling", "Walls", "MenuPlayer", "MenuGhost", "MenuPowerPellet" };
        foreach (string n in names)
        {
            Transform t = transform.Find(n);
            if (t != null) DestroyImmediate(t.gameObject);
        }
    }

    // Same recursive-backtracker approach as LevelBuilder.BuildGrid, just self-contained and much
    // smaller - a maze that fills the whole background instead of one bare hallway. The one
    // difference: chaseRoomColumn's entire column is forced open afterward (see SetupChaseLane),
    // so there's always a clean straight lane for the chase animation regardless of the roll.
    void BuildMaze()
    {
        int cols = roomsX, rows = roomsZ;
        width = cols * 2 + 1;
        depth = rows * 2 + 1;

        isWall = new bool[width, depth];
        for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
                isWall[x, z] = true;

        bool[,] visited = new bool[cols, rows];
        Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        Stack<Vector2Int> stack = new Stack<Vector2Int>();

        Vector2Int start = Vector2Int.zero;
        visited[0, 0] = true;
        isWall[1, 1] = false;
        stack.Push(start);

        while (stack.Count > 0)
        {
            Vector2Int cur = stack.Peek();
            List<Vector2Int> options = new List<Vector2Int>();
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = cur + d;
                if (n.x >= 0 && n.y >= 0 && n.x < cols && n.y < rows && !visited[n.x, n.y])
                    options.Add(d);
            }

            if (options.Count == 0) { stack.Pop(); continue; }

            Vector2Int chosen = options[Random.Range(0, options.Count)];
            Vector2Int next = cur + chosen;
            visited[next.x, next.y] = true;
            isWall[next.x * 2 + 1, next.y * 2 + 1] = false;
            isWall[cur.x * 2 + 1 + chosen.x, cur.y * 2 + 1 + chosen.y] = false;
            stack.Push(next);
        }

        // Every wall between two adjacent rooms that the spanning tree above didn't already open -
        // opening loopOpenRatio of them turns the tree into a properly interconnected maze instead
        // of a dead-end-heavy one.
        List<Vector2Int[]> candidateWalls = new List<Vector2Int[]>();
        for (int rx = 0; rx < cols; rx++)
        {
            for (int rz = 0; rz < rows; rz++)
            {
                foreach (Vector2Int d in dirs)
                {
                    if (d.x < 0 || d.y < 0) continue; // each pair counted once (only +x/+y dirs)
                    Vector2Int n = new Vector2Int(rx, rz) + d;
                    if (n.x >= cols || n.y >= rows) continue;
                    int gx = rx * 2 + 1 + d.x;
                    int gz = rz * 2 + 1 + d.y;
                    if (isWall[gx, gz]) candidateWalls.Add(new[] { new Vector2Int(gx, gz) });
                }
            }
        }
        int extraOpenings = Mathf.RoundToInt(candidateWalls.Count * Mathf.Clamp01(loopOpenRatio));
        for (int i = 0; i < extraOpenings && candidateWalls.Count > 0; i++)
        {
            int pick = Random.Range(0, candidateWalls.Count);
            Vector2Int g = candidateWalls[pick][0];
            isWall[g.x, g.y] = false;
            candidateWalls.RemoveAt(pick);
        }

        // Punch a handful of holes through the outer boundary ring too, into whichever room
        // happens to sit just inside - otherwise that ring is a perfectly solid, unbroken
        // rectangle no matter how open the interior is, which alone reads as "boxed in".
        for (int i = 0; i < boundaryOpenings; i++)
        {
            bool onXEdge = Random.value < 0.5f;
            if (onXEdge)
            {
                int x = Random.value < 0.5f ? 0 : width - 1;
                int roomZ = Random.Range(0, rows);
                isWall[x, roomZ * 2 + 1] = false;
            }
            else
            {
                int z = Random.value < 0.5f ? 0 : depth - 1;
                int roomX = Random.Range(0, cols);
                isWall[roomX * 2 + 1, z] = false;
            }
        }
    }

    void BuildGeometry()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");

        Material wallMat = new Material(lit);
        wallMat.color = new Color(0.05f, 0.08f, 0.3f);
        wallMat.SetFloat("_Smoothness", 0.15f);
        ApplyNeonTexture(wallMat, wallTexture);
        if (wallTexture != null)
        {
            wallMat.SetTextureScale("_BaseMap", new Vector2(cellSize / wallHeight, 1f));
            wallMat.SetTextureScale("_EmissionMap", new Vector2(cellSize / wallHeight, 1f));
        }

        Material floorMat = new Material(lit);
        floorMat.color = new Color(0.05f, 0.05f, 0.08f);
        ApplyNeonTexture(floorMat, floorTexture);
        if (floorTexture != null)
        {
            floorMat.SetTextureScale("_BaseMap", new Vector2(width, depth));
            floorMat.SetTextureScale("_EmissionMap", new Vector2(width, depth));
        }

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(transform);
        floor.transform.localPosition = new Vector3((width - 1) * cellSize / 2f, -0.1f, (depth - 1) * cellSize / 2f);
        floor.transform.localScale = new Vector3(width * cellSize, 0.2f, depth * cellSize);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        if (includeCeiling)
        {
            Material ceilingMat = new Material(lit);
            ceilingMat.color = new Color(0.06f, 0.075f, 0.12f);
            ApplyNeonTexture(ceilingMat, ceilingTexture);
            ceilingMat.SetFloat("_Smoothness", 0.05f);

            GameObject ceiling = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ceiling.name = "Ceiling";
            ceiling.transform.SetParent(transform);
            ceiling.transform.localPosition = new Vector3((width - 1) * cellSize / 2f, wallHeight + 0.1f, (depth - 1) * cellSize / 2f);
            ceiling.transform.localScale = new Vector3(width * cellSize, 0.2f, depth * cellSize);
            ceiling.GetComponent<Renderer>().sharedMaterial = ceilingMat;
        }

        GameObject wallsRoot = new GameObject("Walls");
        wallsRoot.transform.SetParent(transform);
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                if (!isWall[x, z]) continue;
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Wall_" + x + "_" + z;
                wall.transform.SetParent(wallsRoot.transform);
                wall.transform.localPosition = new Vector3(x * cellSize, wallHeight / 2f, z * cellSize);
                wall.transform.localScale = new Vector3(cellSize, wallHeight, cellSize);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;
            }
        }
    }

    static void ApplyNeonTexture(Material mat, Texture2D texture)
    {
        if (texture == null) return;
        mat.color = Color.white;
        mat.SetTexture("_BaseMap", texture);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetTexture("_EmissionMap", texture);
        mat.SetColor("_EmissionColor", Color.white * 2.5f);
    }

    // Forces one whole room column open (purely in the isWall[,] grid, before any geometry gets
    // built from it) so the chase always has an uninterrupted straight lane, then derives
    // pathMin/pathMax/laneWorldX from it - regardless of what roomsX/roomsZ/cellSize are set to.
    void ClearChaseLaneColumn()
    {
        int col = chaseRoomColumn >= 0 && chaseRoomColumn < roomsX ? chaseRoomColumn : roomsX / 2;
        int gridX = col * 2 + 1;
        for (int z = 0; z < depth; z++) isWall[gridX, z] = false;
        ComputeLaneMath();
    }

    // Pure function of the public maze-shape fields (roomsX/roomsZ/cellSize/chaseRoomColumn) -
    // deliberately independent of the isWall grid/width/depth fields so it can be recomputed from
    // ReacquireExisting() too, without needing BuildMaze() to have run first in this session.
    void ComputeLaneMath()
    {
        int col = chaseRoomColumn >= 0 && chaseRoomColumn < roomsX ? chaseRoomColumn : roomsX / 2;
        int gridX = col * 2 + 1;
        int depthCells = roomsZ * 2 + 1;

        laneWorldX = gridX * cellSize;
        pathMin = 1.5f * cellSize;
        pathMax = (depthCells - 1) * cellSize - 1.5f * cellSize;
    }

    // This instance is decoration, not the real controllable player - strip the components that
    // would otherwise read live keyboard/mouse input and CharacterController.Move it around while
    // the menu is up, plus the AudioListener FirstPersonController.Awake() creates on a
    // PlayerViewAnchor child for the real gameplay player's 3rd-person audio fix (which would
    // otherwise fight with the menu's own camera listener). Called both right after a fresh
    // Instantiate (SpawnActors) and every Play when reacquiring one already sitting in the scene
    // (ReacquireExisting) - fpc/cc's disabled state survives being saved into the scene once, but the
    // listener is recreated fresh by Awake() every single Play regardless, so it needs restripping
    // every time too.
    void StripDecorativePlayerComponents(GameObject player)
    {
        var fpc = player.GetComponent<FirstPersonController>();
        if (fpc != null) fpc.enabled = false;
        var cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        var listener = player.GetComponentInChildren<AudioListener>();
        if (listener != null) listener.enabled = false;
    }

    void SpawnActors()
    {
        if (playerPrefab != null)
        {
            playerInstance = Instantiate(playerPrefab, transform);
            playerInstance.name = "MenuPlayer";
            StripDecorativePlayerComponents(playerInstance);
        }

        if (ghostPrefab != null)
        {
            ghostInstance = Instantiate(ghostPrefab, transform);
            ghostInstance.name = "MenuGhost";
            // Ghost.Update() already no-ops without a GameManager in the scene (see Ghost.cs), so it
            // can stay enabled untouched - this script alone drives its position and (via
            // SetGhostScared) which of its baked-in models is showing.
            ghostComponent = ghostInstance.GetComponent<Ghost>();
        }
    }

    // A simple stand-in for the real PowerPellet - this scene has no GameManager/pellet-collection
    // logic to hook into, so it's just a yellow glowing prop the story hides/shows by hand.
    void SpawnPellet()
    {
        pelletInstance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pelletInstance.name = "MenuPowerPellet";
        pelletInstance.transform.SetParent(transform);
        pelletInstance.transform.localPosition = new Vector3(laneWorldX, 0.8f, pathMax);
        pelletInstance.transform.localScale = Vector3.one * 0.8f;
        // DestroyImmediate rather than Destroy - this also runs from the editor-preview context
        // menu below, outside Play mode, where Destroy() is a no-op (and logs a warning).
        DestroyImmediate(pelletInstance.GetComponent<Collider>());

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(lit);
        mat.color = Color.yellow;
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetColor("_EmissionColor", Color.yellow * 1.5f);
        pelletInstance.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // Swaps the ghost's own baked-in model children directly (bypassing Ghost.UpdateVisual, which
    // reads GameManager.PowerModeActive - there's no GameManager in this menu scene) so the same
    // "scared" look from real gameplay shows up here too.
    void SetGhostScared(bool scared)
    {
        if (ghostComponent == null) return;
        var normals = ghostComponent.normalModelInstances;
        int idx = ghostComponent.modelIndex;
        if (normals != null && idx >= 0 && idx < normals.Length && normals[idx] != null)
            normals[idx].SetActive(!scared);
        if (ghostComponent.scaredModelInstance != null)
            ghostComponent.scaredModelInstance.SetActive(scared);
    }

    // How far apart the chaser and fleer are, as a function of where the leader currently is.
    // Eased down to exactly 0 within gapEaseDistance of either end, so at the instant the roles
    // swap (leaderZ pinned to pathMin/pathMax) both actors are already standing on the same spot -
    // no snap, because "who's in front" stops mattering right when it flips.
    float GapAt(float z)
    {
        float fromMin = z - pathMin;
        float fromMax = pathMax - z;
        float nearestEdge = Mathf.Min(fromMin, fromMax);
        float t = gapEaseDistance > 0f ? Mathf.Clamp01(nearestEdge / gapEaseDistance) : 1f;
        return chaseGap * t;
    }

    void Update()
    {
        if (!animateChase) return;

        float dirSign = ghostIsChasing ? 1f : -1f;
        leaderZ += dirSign * leaderSpeed * Time.deltaTime;

        if (ghostIsChasing && leaderZ >= pathMax)
        {
            // Player reaches the power pellet at the far end - it "gets eaten", the ghost turns
            // scared, and the chase reverses.
            leaderZ = pathMax;
            ghostIsChasing = false;
            SetGhostScared(true);
            if (pelletInstance != null) pelletInstance.SetActive(false);
        }
        else if (!ghostIsChasing && leaderZ <= pathMin)
        {
            // Back at the near end - the ghost recovers and the normal chase starts again.
            leaderZ = pathMin;
            ghostIsChasing = true;
            SetGhostScared(false);
            if (pelletInstance != null) pelletInstance.SetActive(true);
        }

        ApplyPositions();
    }

    // Split out of Update() so Generate() can also call it once right after spawning - otherwise
    // an editor-preview generate (which never runs Update(), since that only happens in Play mode)
    // would leave the Player/Ghost sitting at (0,0,0) instead of at their actual starting spot on
    // the lane, defeating the point of being able to preview this without pressing Play.
    void ApplyPositions()
    {
        float dirSign = ghostIsChasing ? 1f : -1f;
        float gap = GapAt(leaderZ);
        float frontZ = leaderZ;
        float backZ = leaderZ - dirSign * gap;
        // Ghost chasing: player is out front fleeing, ghost trails behind. Reversed once the ghost
        // is scared: ghost is out front fleeing, player trails behind giving chase.
        float playerZ = ghostIsChasing ? frontZ : backZ;
        float ghostZ = ghostIsChasing ? backZ : frontZ;

        Quaternion faceRot = Quaternion.LookRotation(new Vector3(0f, 0f, dirSign), Vector3.up);

        if (playerInstance != null)
        {
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            float weave = playerLane + Mathf.Sin(Time.time * weaveSpeed) * weaveAmount;
            playerInstance.transform.localPosition = new Vector3(laneWorldX + weave, playerRestY + bob, playerZ);
            playerInstance.transform.rotation = faceRot;
        }

        if (ghostInstance != null)
        {
            float bob = Mathf.Sin(Time.time * bobSpeed + 1.7f) * bobHeight;
            float weave = ghostLane + Mathf.Sin(Time.time * weaveSpeed + 2.4f) * weaveAmount;
            ghostInstance.transform.localPosition = new Vector3(laneWorldX + weave, ghostRestY + bob, ghostZ);
            ghostInstance.transform.rotation = faceRot;
        }

        if (pelletInstance != null && pelletInstance.activeSelf)
        {
            pelletInstance.transform.Rotate(Vector3.up, 60f * Time.deltaTime, Space.World);
            float s = 1f + Mathf.Sin(Time.time * 4f) * 0.15f;
            pelletInstance.transform.localScale = Vector3.one * 0.8f * s;
        }
    }
}
