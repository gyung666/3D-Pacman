using System.Collections.Generic;
using UnityEngine;

public class LevelBuilder : MonoBehaviour
{
    [Header("Maze size / difficulty (stage 1-5 explicit; holds at stage 5's values after that)")]
    // Score-pellet target per stage. Map size is derived FROM this (see RoomsForOpenCellTarget) so
    // the maze is always roughly "full" of this many score pellets rather than the pellet count
    // being a leftover byproduct of a separately-tuned maze size.
    public int[] pelletCountByStage = { 20, 30, 40, 50, 60 };
    public float powerPelletRatio = 0.10f;
    public float staminaPelletRatio = 0.30f;
    public float cellSize = 4f;
    public float wallHeight = 3.5f;

    // Explicit per-stage headcounts, same convention as pelletCountByStage - maps shrank with the
    // lower pellet targets, so a linear "+1 ghost every stage" formula was packing relatively more
    // ghosts into relatively less maze than intended. Phantom ghosts start later than ceiling
    // ghosts on purpose: a ghost that ignores every wall is a much bigger threat per-unit than one
    // more normal chaser.
    public int[] ghostCountByStage = { 4, 4, 4, 5, 6 };
    public int[] ceilingGhostCountByStage = { 0, 1, 2, 2, 3 };
    public int[] phantomGhostCountByStage = { 0, 0, 1, 1, 2 };
    // Cell-hop (BFS) distance a ghost spawn must be from the player's spawn cell to count as "safe" -
    // below this, ChooseGhostSpawns() won't place one there except as a last resort (see its comment).
    // Keeps a stage from ever opening with a ghost spawning right on top of, or immediately in front
    // of, a player who hasn't even had a chance to move yet.
    public int ghostSpawnMinDistanceFromPlayer = 6;

    // EnsureGameManager() destroys and recreates GameManager every Play start (see its own comment
    // for why), which wipes any clip references assigned directly on that GameObject in the scene -
    // so the one-shot SFX clips live here instead, on a component that's never destroyed, and get
    // copied onto the fresh GameManager/AudioSource each time.
    [Header("GameManager one-shot SFX (survives GameManager's destroy+recreate cycle - see EnsureGameManager)")]
    public AudioClip stageClearClip;
    public AudioClip stageClearNextClip;
    public AudioClip playerDeathClip;
    public AudioClip restartClip;
    public AudioClip mainMenuButtonClip;
    // Looping "buff active" sound for the power mode duration - also relayed onto GameManager
    // rather than played from here, since GameManager already owns the power-mode timer/events.
    public AudioClip powerAuraClip;

    // Pellets are built procedurally in SpawnPickups() below (no prefab to bake a clip onto), so
    // their eat-sound clips are assigned from here right after each one is created.
    [Header("Pellet SFX")]
    public AudioClip pelletEatClip;
    public AudioClip staminaEatClip;
    public AudioClip powerPelletEatClip;

    [Header("Prefabs (edit these directly for size/behavior)")]
    public GameObject playerPrefab;
    public GameObject ghostPrefab;
    public GameObject ceilingGhostPrefab;
    public GameObject phantomGhostPrefab;

    [Header("VARCO neon textures (optional - leave empty to keep the flat-color look)")]
    public Texture2D wallNeonTexture;
    public Texture2D floorNeonTexture;
    public Texture2D ceilingNeonTexture;
    // Multiplies the texture's own color for emission, so only the bright neon-line pixels bloom
    // while the dark panel/tile pixels stay dark (texture_color * this, not a flat overlay).
    public float wallEmissionStrength = 2.5f;
    public float floorEmissionStrength = 2.5f;
    public float ceilingEmissionStrength = 2.5f;
    // How many times the floor/ceiling texture repeats per maze cell (cellSize world units). Floor
    // and ceiling size change every stage, so this can't be baked into the texture's own UVs - it's
    // reapplied whenever they're rebuilt (see BuildFloorWallsCeiling).
    public float floorTileRepeatsPerCell = 1f;
    public float ceilingTileRepeatsPerCell = 1f;

    // The ghost prefab's capsule is a standard Unity primitive, whose local mesh half-height is
    // always exactly 1 — multiplying by localScale.y gives the real half-height, so the ghost's
    // feet land exactly on the floor instead of being sunk halfway into it.
    float GhostRestY => ghostPrefab != null ? ghostPrefab.transform.localScale.y : 1.5f;

    public Color[] ghostColors = new Color[]
    {
        new Color(1f, 0.2f, 0.2f),
        new Color(1f, 0.5f, 0.8f),
        new Color(0.2f, 1f, 1f),
        new Color(1f, 0.6f, 0.1f),
        new Color(0.6f, 0.2f, 1f),
        new Color(0.2f, 1f, 0.4f),
        new Color(1f, 1f, 0.3f),
        new Color(0.9f, 0.4f, 0.4f),
    };

    [Header("Stage tracking")]
    public int currentStage = 1;
    // Lets a scene boot directly into a later stage instead of always starting at 1 - used by the
    // per-stage test scenes (Stage2/3/4/5.unity, see PROJECT_NOTES.md) so a stage's ghost mix/pellet
    // count/difficulty can be looked at (and heard) directly without playing through every stage
    // before it. Leave at 1 for the normal MainMenu -> Stage flow.
    public int startingStage = 1;

    Material wallMaterial;
    Material floorMaterial;
    Material ceilingMaterial;
    Material pelletMaterial;
    Material powerPelletMaterial;
    Material staminaPelletMaterial;
    bool materialsBuilt;
    Mesh wallCubeMesh;

    int width;
    int depth;
    bool[,] isWall;
    Vector2Int playerSpawnCell;
    public Vector2Int PlayerSpawnCell => playerSpawnCell;
    List<Vector2Int> ghostSpawnCells;
    List<Vector2Int> powerPelletCells;
    List<Vector2Int> staminaPelletCells;
    int pendingPelletCount;

    GameObject floorObj;
    GameObject ceilingObj;
    GameObject wallsRoot;
    GameObject pickupsRoot;
    GameObject ghostsRoot;

    void Awake()
    {
        EnsureGameManager();
        // Always a fresh roll — maze shape, pellet placement, and every spawn position are
        // randomized from scratch each time Play starts (this also wipes any layout left over
        // from using "Generate Maze Now" in the Editor).
        ClearStageObjects();
        RemoveExistingPlayer();
        BuildMaterials();

        // Restarting after death (GameManager's R-key handler) sets this to the stage the player
        // died on right before reloading the scene - a static survives the reload even though every
        // instance field (startingStage included) gets wiped, so a "restart" lands back on the same
        // stage instead of always reopening at startingStage. Consumed immediately so it doesn't leak
        // into a later fresh Play.
        int effectiveStage = startingStage;
        if (GameManager.pendingRestartStage >= 1)
        {
            effectiveStage = GameManager.pendingRestartStage;
            GameManager.pendingRestartStage = -1;
        }
        currentStage = effectiveStage;
        GameManager.Instance.stage = effectiveStage;

        BuildStage();
        SpawnPlayer();

        GameManager.Instance.totalPellets = pendingPelletCount;
        GameManager.Instance.OnStageAdvance += HandleStageAdvance;
    }

    // Run this from the Inspector's component context menu (⋮ next to LevelBuilder, or right-click the
    // header) to preview a stage-1 layout in the Editor WITHOUT pressing Play. Note that pressing Play
    // always rerolls a brand new random maze anyway, so this is just for looking around.
    [ContextMenu("Generate Maze Now")]
    public void GenerateMazeInEditor()
    {
        EnsureGameManager();
        BuildMaterials();
        ClearStageObjects();
        RemoveExistingPlayer();
        currentStage = 1;
        BuildStage();
        SpawnPlayer();
        MarkDirty();
    }

    void HandleStageAdvance()
    {
        currentStage = GameManager.Instance.stage;
        BuildMaterials();
        ClearStageObjects();
        BuildStage();
        RepositionPlayer();
        GameManager.Instance.totalPellets = pendingPelletCount;
    }

    void BuildMaterials()
    {
        if (materialsBuilt) return;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");

        wallMaterial = new Material(lit);
        wallMaterial.color = new Color(0.05f, 0.08f, 0.3f);
        wallMaterial.SetFloat("_Smoothness", 0.15f);
        ApplyNeonTexture(wallMaterial, wallNeonTexture, wallEmissionStrength);

        floorMaterial = new Material(lit);
        floorMaterial.color = new Color(0.05f, 0.05f, 0.08f);
        ApplyNeonTexture(floorMaterial, floorNeonTexture, floorEmissionStrength);

        ceilingMaterial = new Material(lit);
        // Tinted to match the wall/floor neon texture's own dark-navy background tone, so the
        // ceiling reads as part of the same material palette instead of pure flat black even
        // when no ceiling texture is assigned.
        ceilingMaterial.color = new Color(0.06f, 0.075f, 0.12f);
        ApplyNeonTexture(ceilingMaterial, ceilingNeonTexture, ceilingEmissionStrength);
        ceilingMaterial.SetFloat("_Smoothness", 0.05f);

        pelletMaterial = new Material(lit);
        pelletMaterial.color = Color.white;
        pelletMaterial.EnableKeyword("_EMISSION");
        pelletMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        pelletMaterial.SetColor("_EmissionColor", Color.white * 1f);

        powerPelletMaterial = new Material(lit);
        powerPelletMaterial.color = Color.yellow;
        powerPelletMaterial.EnableKeyword("_EMISSION");
        powerPelletMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        powerPelletMaterial.SetColor("_EmissionColor", Color.yellow * 1.5f);

        Color staminaGreen = new Color(0.2f, 1f, 0.3f);
        staminaPelletMaterial = new Material(lit);
        staminaPelletMaterial.color = staminaGreen;
        staminaPelletMaterial.EnableKeyword("_EMISSION");
        staminaPelletMaterial.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        staminaPelletMaterial.SetColor("_EmissionColor", staminaGreen * 1.5f);

        materialsBuilt = true;
    }

    // Wires a texture as both base color and emission source, so the neon lines baked into the
    // texture glow (feeding Bloom) while the dark background pixels stay dark - a flat emission
    // color would wash out the whole surface instead of just the lines. No-op if texture is null,
    // which keeps the original flat-color material untouched.
    static void ApplyNeonTexture(Material mat, Texture2D texture, float emissionStrength)
    {
        if (texture == null) return;
        mat.color = Color.white;
        mat.SetTexture("_BaseMap", texture);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetTexture("_EmissionMap", texture);
        mat.SetColor("_EmissionColor", Color.white * emissionStrength);
    }

    // Unity's built-in Cube primitive has one quirk: of its 4 side faces, the one facing -Z comes
    // with its V texture coordinate flipped relative to the other three (+Z, +X, -X) - confirmed by
    // dumping the mesh's vertices/normals/uv directly. Invisible for a flat color, but with a wall
    // texture that has an asymmetric vertical design (e.g. one stripe near the top, a different
    // stripe pattern lower down), every wall whose visible face happens to point -Z shows that
    // pattern upside-down relative to its neighbors - most obvious at corners, where two
    // differently-facing walls meet and their stripes visibly land at different heights. Fixing it
    // by hand-flipping just that face's V once (cached, shared by every wall) makes the texture read
    // the same way regardless of which direction a given wall segment happens to face.
    Mesh GetWallCubeMesh()
    {
        if (wallCubeMesh != null) return wallCubeMesh;

        GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wallCubeMesh = Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
        wallCubeMesh.name = "WallCubeFixedUV";
        DestroyImmediate(temp);

        Vector3[] normals = wallCubeMesh.normals;
        Vector2[] uv = wallCubeMesh.uv;
        for (int i = 0; i < normals.Length; i++)
        {
            if (normals[i] == new Vector3(0f, 0f, -1f))
                uv[i] = new Vector2(uv[i].x, 1f - uv[i].y);
        }
        wallCubeMesh.uv = uv;
        return wallCubeMesh;
    }

    void BuildStage()
    {
        // Clamp to the length of the tuned array — stage 10+ just keeps playing stage 9's numbers
        // forever instead of extrapolating into untested territory.
        int stageIndex = Mathf.Clamp(currentStage, 1, pelletCountByStage.Length);
        int pelletTarget = pelletCountByStage[stageIndex - 1];
        int powerCount = Mathf.Max(1, Mathf.RoundToInt(pelletTarget * powerPelletRatio));
        int staminaCount = Mathf.Max(1, Mathf.RoundToInt(pelletTarget * staminaPelletRatio));
        int ghostCount = ghostCountByStage[Mathf.Clamp(stageIndex, 1, ghostCountByStage.Length) - 1];
        int ceilingCount = ceilingGhostCountByStage[Mathf.Clamp(stageIndex, 1, ceilingGhostCountByStage.Length) - 1];
        int phantomCount = phantomGhostCountByStage[Mathf.Clamp(stageIndex, 1, phantomGhostCountByStage.Length) - 1];

        // Reserve one cell for the player spawn plus one per ghost/power/stamina spawn, then size
        // the maze so roughly `pelletTarget` cells are left over for score pellets.
        int reserved = 1 + ghostCount + powerCount + staminaCount;
        int roomCols, roomRows;
        RoomsForOpenCellTarget(pelletTarget + reserved, out roomCols, out roomRows);

        BuildGrid(roomCols, roomRows);
        BuildFloorWallsCeiling();
        ghostSpawnCells = ChooseGhostSpawns(ghostCount);
        powerPelletCells = ChoosePowerPelletCells(powerCount);
        staminaPelletCells = ChooseStaminaPelletCells(staminaCount);
        SpawnPickups(pelletTarget);
        SpawnGhosts();
        SpawnCeilingGhosts(ceilingCount);
        SpawnPhantomGhosts(phantomCount);
    }

    // The recursive-backtracker grid below produces roughly (cols*rows) room-center cells plus
    // (cols*rows - 1) spanning-tree connector cells between them, i.e. ~2*cols*rows open cells
    // total (the small number of extra loop-opening cells is ignored as noise). A square room
    // grid only lets that total grow in big jumps (e.g. 6x6 -> 7x7 adds 26 cells at once), which
    // tends to overshoot the target by a lot. Allowing rows/cols to differ gives much finer
    // control - stepping just one dimension at a time - so we can land on the smallest room grid
    // whose ~2*cols*rows estimate still clears the target, i.e. score pellets end up a little
    // OVER the per-stage target rather than under or wildly over. The row search is windowed to
    // +/-2 around sqrt(targetRooms) rather than the full 4-20 range - without that, a target that
    // happens to factor evenly (e.g. 68 = 4x17) would win on raw cell count alone and produce a
    // corridor-shaped maze instead of a roughly square one. Ties (same total rooms) prefer the
    // squarer shape.
    static void RoomsForOpenCellTarget(int openCellsNeeded, out int cols, out int rows)
    {
        int targetRooms = Mathf.CeilToInt((openCellsNeeded + 1) / 2f);
        int side = Mathf.RoundToInt(Mathf.Sqrt(targetRooms));
        int rMin = Mathf.Clamp(side - 2, 4, 20);
        int rMax = Mathf.Clamp(side + 2, 4, 20);

        cols = 4;
        rows = 4;
        int bestTotal = int.MaxValue;
        for (int r = rMin; r <= rMax; r++)
        {
            int c = Mathf.Clamp(Mathf.CeilToInt((float)targetRooms / r), 4, 20);
            int total = c * r;
            if (total < targetRooms) continue; // c got clamped down and can't reach the target with this many rows

            bool better = total < bestTotal ||
                (total == bestTotal && Mathf.Abs(c - r) < Mathf.Abs(cols - rows));
            if (better)
            {
                bestTotal = total;
                cols = c;
                rows = r;
            }
        }
    }

    void ClearStageObjects()
    {
        DestroyNamedChild(ref floorObj, "Floor");
        DestroyNamedChild(ref ceilingObj, "Ceiling");
        DestroyNamedChild(ref wallsRoot, "Walls");
        DestroyNamedChild(ref pickupsRoot, "Pickups");
        DestroyNamedChild(ref ghostsRoot, "Ghosts");
    }

    // Falls back to finding-by-name because the cached reference fields aren't serialized and are lost
    // whenever the scene reloads (domain reload, editor restart) — the actual child objects persist fine.
    void DestroyNamedChild(ref GameObject cached, string childName)
    {
        GameObject obj = cached;
        if (obj == null)
        {
            Transform t = transform.Find(childName);
            if (t != null) obj = t.gameObject;
        }
        if (obj != null) DestroyImmediate(obj);
        cached = null;
    }

    void RemoveExistingPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) DestroyImmediate(player);
    }

    // Randomized recursive-backtracker maze: every room is a single walkable cell, connectors between
    // adjacent rooms are carved one at a time, producing 1-wide corridors with plenty of dead ends
    // (a spanning tree). A few extra connectors are then punched through to add some loop shortcuts.
    void BuildGrid(int roomCols, int roomRows)
    {
        width = roomCols * 2 + 1;
        depth = roomRows * 2 + 1;

        isWall = new bool[width, depth];
        for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
                isWall[x, z] = true;

        bool[,] visited = new bool[roomCols, roomRows];
        Vector2Int[] roomDirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        Stack<Vector2Int> stack = new Stack<Vector2Int>();

        Vector2Int startRoom = Vector2Int.zero;
        visited[0, 0] = true;
        CarveRoom(startRoom);
        stack.Push(startRoom);

        while (stack.Count > 0)
        {
            Vector2Int cur = stack.Peek();
            List<Vector2Int> options = new List<Vector2Int>();
            foreach (Vector2Int d in roomDirs)
            {
                Vector2Int n = cur + d;
                if (n.x >= 0 && n.y >= 0 && n.x < roomCols && n.y < roomRows && !visited[n.x, n.y])
                    options.Add(d);
            }

            if (options.Count == 0) { stack.Pop(); continue; }

            Vector2Int chosenDir = options[Random.Range(0, options.Count)];
            Vector2Int next = cur + chosenDir;
            visited[next.x, next.y] = true;
            CarveRoom(next);
            CarveWallBetween(cur, chosenDir);
            stack.Push(next);
        }

        int extraOpenings = Mathf.Max(3, (roomCols * roomRows) / 5);
        for (int i = 0; i < extraOpenings; i++)
        {
            Vector2Int room = new Vector2Int(Random.Range(0, roomCols), Random.Range(0, roomRows));
            Vector2Int dir = roomDirs[Random.Range(0, roomDirs.Length)];
            Vector2Int n = room + dir;
            if (n.x < 0 || n.y < 0 || n.x >= roomCols || n.y >= roomRows) continue;
            CarveWallBetween(room, dir);
        }

        // Dead-end reduction: a pure recursive-backtracker maze is a spanning tree, so most rooms
        // end up as dead ends (exactly one connection) - hitting one means backtracking the whole
        // way you came. Punch one extra opening from most dead ends into a random neighbor, turning
        // them into through-paths or short loops. A third are deliberately left alone so the maze
        // still has some real dead ends instead of turning into an open grid.
        // Classified from a snapshot taken BEFORE any of this pass's own edits: resolving one dead
        // end can incidentally give a neighboring dead end a second connection too, so scanning and
        // mutating in the same pass let earlier rooms silently "resolve" later ones without ever
        // rolling their own odds - in practice that collapsed dead ends to near zero instead of ~66%.
        List<(Vector2Int room, List<Vector2Int> closedDirs)> deadEnds = new List<(Vector2Int, List<Vector2Int>)>();
        for (int rx = 0; rx < roomCols; rx++)
        {
            for (int ry = 0; ry < roomRows; ry++)
            {
                Vector2Int room = new Vector2Int(rx, ry);
                List<Vector2Int> closedDirs = new List<Vector2Int>();
                int openConnections = 0;
                foreach (Vector2Int d in roomDirs)
                {
                    Vector2Int n = room + d;
                    if (n.x < 0 || n.y < 0 || n.x >= roomCols || n.y >= roomRows) continue;
                    if (isWall[rx * 2 + 1 + d.x, ry * 2 + 1 + d.y]) closedDirs.Add(d);
                    else openConnections++;
                }

                if (openConnections == 1 && closedDirs.Count > 0) deadEnds.Add((room, closedDirs));
            }
        }

        foreach (var (room, closedDirs) in deadEnds)
        {
            if (Random.value < 0.15f) continue; // leave a few dead ends as real dead ends
            Vector2Int chosen = closedDirs[Random.Range(0, closedDirs.Count)];
            CarveWallBetween(room, chosen);
        }

        ApplyMazeToStaticGrid();

        List<Vector2Int> allOpenCells = new List<Vector2Int>();
        for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
                if (!isWall[x, z]) allOpenCells.Add(new Vector2Int(x, z));
        playerSpawnCell = allOpenCells[Random.Range(0, allOpenCells.Count)];
    }

    void ApplyMazeToStaticGrid()
    {
        MazeGrid.cellSize = cellSize;
        MazeGrid.origin = Vector3.zero;
        MazeGrid.width = width;
        MazeGrid.height = depth;
        MazeGrid.walkable = new bool[width, depth];
        MazeGrid.openCells = new List<Vector3>();

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                MazeGrid.walkable[x, z] = !isWall[x, z];
                if (!isWall[x, z]) MazeGrid.openCells.Add(MazeGrid.CellToWorld(x, z));
            }
        }
    }

    void CarveRoom(Vector2Int room)
    {
        isWall[room.x * 2 + 1, room.y * 2 + 1] = false;
    }

    void CarveWallBetween(Vector2Int room, Vector2Int dir)
    {
        int gx = room.x * 2 + 1 + dir.x;
        int gz = room.y * 2 + 1 + dir.y;
        isWall[gx, gz] = false;
    }

    void BuildFloorWallsCeiling()
    {
        floorObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floorObj.name = "Floor";
        floorObj.transform.SetParent(transform);
        floorObj.transform.position = new Vector3((width - 1) * cellSize / 2f, -0.1f, (depth - 1) * cellSize / 2f);
        floorObj.transform.localScale = new Vector3(width * cellSize, 0.2f, depth * cellSize);
        floorObj.GetComponent<Renderer>().sharedMaterial = floorMaterial;
        // Floor is a single cube scaled to the whole maze, and maze size changes every stage, so the
        // texture tiling has to be recomputed here each time rather than set once in BuildMaterials -
        // otherwise the hex pattern would stretch to fit the cube instead of repeating per cell.
        if (floorNeonTexture != null)
        {
            Vector2 tiling = new Vector2(width * floorTileRepeatsPerCell, depth * floorTileRepeatsPerCell);
            floorMaterial.SetTextureScale("_BaseMap", tiling);
            floorMaterial.SetTextureScale("_EmissionMap", tiling);
        }

        ceilingObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ceilingObj.name = "Ceiling";
        ceilingObj.transform.SetParent(transform);
        ceilingObj.transform.position = new Vector3((width - 1) * cellSize / 2f, wallHeight + 0.1f, (depth - 1) * cellSize / 2f);
        ceilingObj.transform.localScale = new Vector3(width * cellSize, 0.2f, depth * cellSize);
        ceilingObj.GetComponent<Renderer>().sharedMaterial = ceilingMaterial;
        if (ceilingNeonTexture != null)
        {
            Vector2 tiling = new Vector2(width * ceilingTileRepeatsPerCell, depth * ceilingTileRepeatsPerCell);
            ceilingMaterial.SetTextureScale("_BaseMap", tiling);
            ceilingMaterial.SetTextureScale("_EmissionMap", tiling);
        }

        wallsRoot = new GameObject("Walls");
        wallsRoot.transform.SetParent(transform);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                if (!isWall[x, z]) continue;
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Wall_" + x + "_" + z;
                wall.transform.SetParent(wallsRoot.transform);
                Vector3 basePos = MazeGrid.CellToWorld(x, z);
                wall.transform.position = new Vector3(basePos.x, wallHeight / 2f, basePos.z);
                wall.transform.localScale = new Vector3(cellSize, wallHeight, cellSize);
                wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
                wall.GetComponent<MeshFilter>().sharedMesh = GetWallCubeMesh();
            }
        }
    }

    // Randomized (like the pellet placement below), but with a safety floor pellets don't need:
    // every cell at least ghostSpawnMinDistanceFromPlayer away is shuffled together as the preferred
    // pool, and only if there aren't enough of those to seat every ghost (a very small maze) does it
    // fall back to the closer cells too - farthest-first among just those, so it degrades toward the
    // old behavior instead of ever placing a ghost right on top of a player who hasn't moved yet.
    List<Vector2Int> ChooseGhostSpawns(int ghostCount)
    {
        Dictionary<Vector2Int, int> distances = MazeGrid.BfsDistances(playerSpawnCell);
        List<KeyValuePair<Vector2Int, int>> safe = new List<KeyValuePair<Vector2Int, int>>();
        List<KeyValuePair<Vector2Int, int>> tooClose = new List<KeyValuePair<Vector2Int, int>>();
        foreach (var kv in distances)
        {
            if (kv.Key == playerSpawnCell) continue;
            if (kv.Value >= ghostSpawnMinDistanceFromPlayer) safe.Add(kv);
            else tooClose.Add(kv);
        }
        Shuffle(safe);
        tooClose.Sort((a, b) => b.Value.CompareTo(a.Value));

        List<KeyValuePair<Vector2Int, int>> candidates = new List<KeyValuePair<Vector2Int, int>>(safe);
        candidates.AddRange(tooClose);

        return PickSpread(candidates, ghostCount, null);
    }

    // Power/stamina pellets used to be placed by distance from the player's spawn (farthest-first
    // for power, closest-first for stamina, as a deliberate "far-flung reward" vs "reachable safety
    // net" split) - but that meant every run's power pellets clustered in whichever single region of
    // the maze happened to be farthest from spawn, which read as suspiciously lopsided rather than
    // random. Shuffled order keeps PickSpread's ">= 4 apart" spacing rule (so they still don't clump
    // on top of each other) without biasing WHERE in the maze that spread ends up.
    List<Vector2Int> ChoosePowerPelletCells(int powerCount)
    {
        Dictionary<Vector2Int, int> distances = MazeGrid.BfsDistances(playerSpawnCell);
        List<KeyValuePair<Vector2Int, int>> candidates = new List<KeyValuePair<Vector2Int, int>>();
        foreach (var kv in distances)
        {
            if (kv.Key == playerSpawnCell) continue;
            if (ghostSpawnCells.Contains(kv.Key)) continue;
            candidates.Add(kv);
        }
        Shuffle(candidates);

        return PickSpread(candidates, powerCount, null);
    }

    // Stamina pellets are chosen after power pellets (see BuildStage()), so this is the only one of
    // the pair that can look at the other's cells - passing powerPelletCells as `avoid` keeps stamina
    // pellets the same minimum distance from every power pellet that PickSpread already keeps them
    // from each other, so the two types don't end up clumped together even though neither one alone
    // would look clustered.
    List<Vector2Int> ChooseStaminaPelletCells(int staminaCount)
    {
        Dictionary<Vector2Int, int> distances = MazeGrid.BfsDistances(playerSpawnCell);
        List<KeyValuePair<Vector2Int, int>> candidates = new List<KeyValuePair<Vector2Int, int>>();
        foreach (var kv in distances)
        {
            if (kv.Key == playerSpawnCell) continue;
            if (ghostSpawnCells.Contains(kv.Key)) continue;
            if (powerPelletCells.Contains(kv.Key)) continue;
            candidates.Add(kv);
        }
        Shuffle(candidates);

        return PickSpread(candidates, staminaCount, null, powerPelletCells);
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    // Greedily picks cells from the given candidate order while keeping them spaced apart from both
    // each other AND (if given) an already-placed `avoid` set from a different pass (e.g. stamina
    // pellets spacing themselves from power pellets, see ChooseStaminaPelletCells). A single count
    // like 45 stamina pellets on stage 5 can genuinely be too many to all seat >= 4 apart in the
    // maze's finite cell count, so instead of an all-or-nothing spacing rule, this shrinks the
    // required distance one step at a time (4, 3, 2, 1) - most pellets still land nicely spread, and
    // only the ones that literally can't fit any other way end up closer, rather than every leftover
    // pellet dropping straight to "anywhere at all" the instant 4 fails once. Only if even 1-apart
    // can't seat everyone (a maze far too small for this pellet count) does it fall back to ignoring
    // spacing entirely, so a stage can never come up short of pellets over a spacing preference.
    List<Vector2Int> PickSpread(List<KeyValuePair<Vector2Int, int>> sorted, int count, List<Vector2Int> exclude, List<Vector2Int> avoid = null)
    {
        List<Vector2Int> chosen = new List<Vector2Int>();
        for (int minDist = 4; minDist >= 1 && chosen.Count < count; minDist--)
        {
            foreach (var kv in sorted)
            {
                if (chosen.Count >= count) break;
                Vector2Int cell = kv.Key;
                if (chosen.Contains(cell)) continue;
                if (exclude != null && exclude.Contains(cell)) continue;
                if (IsTooCloseToAny(cell, chosen, minDist) || IsTooCloseToAny(cell, avoid, minDist)) continue;
                chosen.Add(cell);
            }
        }

        int idx = 0;
        while (chosen.Count < count && idx < sorted.Count)
        {
            Vector2Int cell = sorted[idx].Key;
            if (!chosen.Contains(cell) && (exclude == null || !exclude.Contains(cell)))
                chosen.Add(cell);
            idx++;
        }
        return chosen;
    }

    static bool IsTooCloseToAny(Vector2Int cell, List<Vector2Int> others, int minDist)
    {
        if (others == null) return false;
        foreach (Vector2Int c in others)
            if (Mathf.Abs(c.x - cell.x) + Mathf.Abs(c.y - cell.y) < minDist) return true;
        return false;
    }

    void SpawnPlayer()
    {
        Vector3 spawnPos = MazeGrid.CellToWorld(playerSpawnCell.x, playerSpawnCell.y) + Vector3.up * 1f;
        GameObject player = Instantiate(playerPrefab, spawnPos, Quaternion.identity);
        player.name = "Player";
        player.tag = "Player";

        WirePlayerCamera(player);
    }

    void WirePlayerCamera(GameObject player)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("PlayerCamera");
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            camObj.tag = "MainCamera";
        }

        FirstPersonController fpc = player.GetComponent<FirstPersonController>();
        if (fpc != null) fpc.playerCamera = cam;
    }

    void RepositionPlayer()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        Vector3 spawnPos = MazeGrid.CellToWorld(playerSpawnCell.x, playerSpawnCell.y) + Vector3.up * 1f;

        cc.enabled = false;
        player.transform.position = spawnPos;
        cc.enabled = true;
    }

    // Regular (score) pellets are capped at exactly pelletTarget instead of filling every leftover
    // open cell - the maze's room grid is sized to the smallest one that CLEARS the target (see
    // RoomsForOpenCellTarget), so it always has some surplus open cells, which used to all get a
    // pellet and made the actual count consistently overshoot the per-stage target. The surplus
    // cells are chosen for exclusion at RANDOM (via Shuffle) rather than however raster order
    // happens to leave them, so leftover bare-floor tiles are scattered through the maze instead of
    // always clustered in whichever corner the scan reaches last.
    void SpawnPickups(int pelletTarget)
    {
        pickupsRoot = new GameObject("Pickups");
        pickupsRoot.transform.SetParent(transform);

        List<Vector2Int> pelletCells = new List<Vector2Int>();

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                if (isWall[x, z]) continue;
                Vector2Int cell = new Vector2Int(x, z);
                if (cell == playerSpawnCell) continue;
                if (ghostSpawnCells.Contains(cell)) continue;

                Vector3 pos = MazeGrid.CellToWorld(x, z);

                if (powerPelletCells.Contains(cell))
                {
                    GameObject pp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    pp.name = "PowerPellet";
                    pp.transform.SetParent(pickupsRoot.transform);
                    pp.transform.position = pos + Vector3.up * 0.8f;
                    pp.transform.localScale = Vector3.one * 0.8f;
                    pp.GetComponent<Renderer>().sharedMaterial = powerPelletMaterial;
                    pp.GetComponent<Collider>().isTrigger = true;
                    pp.AddComponent<PowerPellet>().eatClip = powerPelletEatClip;
                }
                else if (staminaPelletCells.Contains(cell))
                {
                    GameObject sp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    sp.name = "StaminaPellet";
                    sp.transform.SetParent(pickupsRoot.transform);
                    sp.transform.position = pos + Vector3.up * 0.7f;
                    sp.transform.localScale = Vector3.one * 0.6f;
                    sp.GetComponent<Renderer>().sharedMaterial = staminaPelletMaterial;
                    sp.GetComponent<Collider>().isTrigger = true;
                    sp.AddComponent<StaminaPellet>().eatClip = staminaEatClip;
                }
                else
                {
                    pelletCells.Add(cell);
                }
            }
        }

        Shuffle(pelletCells);
        int spawnCount = Mathf.Min(pelletTarget, pelletCells.Count);
        for (int i = 0; i < spawnCount; i++)
        {
            Vector3 pos = MazeGrid.CellToWorld(pelletCells[i].x, pelletCells[i].y);
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "Pellet";
            p.transform.SetParent(pickupsRoot.transform);
            p.transform.position = pos + Vector3.up * 0.6f;
            p.transform.localScale = Vector3.one * 0.3f;
            p.GetComponent<Renderer>().sharedMaterial = pelletMaterial;
            p.GetComponent<Collider>().isTrigger = true;
            p.AddComponent<Pellet>().eatClip = pelletEatClip;
        }

        pendingPelletCount = spawnCount;
    }

    void SpawnGhosts()
    {
        ghostsRoot = new GameObject("Ghosts");
        ghostsRoot.transform.SetParent(transform);

        for (int i = 0; i < ghostSpawnCells.Count; i++)
        {
            Color c = ghostColors[i % ghostColors.Length];
            Ghost ghost = CreateGhostAt(ghostSpawnCells[i], c, ghostsRoot.transform, i % 4);
            ghost.personality = i % 4;
            ghost.scatterCell = ghostSpawnCells[(i + ghostSpawnCells.Count / 2) % ghostSpawnCells.Count];
        }
    }

    // Used both for normal ghost spawns and for a ceiling ghost that has just dropped onto the floor.
    // Size/collider/movement defaults all live on the Ghost prefab now — only the per-spawn color/model vary here.
    Ghost CreateGhostAt(Vector2Int cell, Color color, Transform parent, int modelIndex)
    {
        Vector3 basePos = MazeGrid.CellToWorld(cell.x, cell.y);
        Vector3 pos = new Vector3(basePos.x, GhostRestY, basePos.z);
        GameObject g = Instantiate(ghostPrefab, pos, Quaternion.identity, parent);
        g.name = "Ghost";

        Ghost ghost = g.GetComponent<Ghost>();
        ghost.modelIndex = ((modelIndex % 4) + 4) % 4;
        ghost.normalColor = color;
        ghost.UpdateVisual(); // reflects modelIndex immediately, including in edit-mode preview (Start() hasn't run yet)
        return ghost;
    }

    void SpawnCeilingGhosts(int count)
    {
        for (int i = 0; i < count && i < ghostSpawnCells.Count; i++)
        {
            Vector2Int cell = ghostSpawnCells[ghostSpawnCells.Count - 1 - i];
            Vector3 basePos = MazeGrid.CellToWorld(cell.x, cell.y);
            Vector3 spawnPos = new Vector3(basePos.x, wallHeight - 0.5f, basePos.z);

            GameObject g = Instantiate(ceilingGhostPrefab, spawnPos, Quaternion.Euler(180f, 0f, 0f), ghostsRoot.transform);
            g.name = "CeilingGhost_" + i;

            CeilingGhost cg = g.GetComponent<CeilingGhost>();
            cg.groundHeight = GhostRestY;
            cg.Init(wallHeight);
        }
    }

    // Phantom ghosts wander/chase in straight lines through every interior wall (see PhantomGhost.cs)
    // instead of following MazeGrid, so all they need from here is a starting cell and the maze's
    // overall footprint to bounce around inside - no path data, no per-cell reservation.
    void SpawnPhantomGhosts(int count)
    {
        if (phantomGhostPrefab == null) return;

        // Inset by half a cell from the outer wall ring's centerline, matching the floor/ceiling's
        // actual footprint - lets the phantom roam the whole maze but keeps it from drifting out
        // past the last row of boundary walls into the void beyond.
        Vector2 minBounds = new Vector2(cellSize * 0.5f, cellSize * 0.5f);
        Vector2 maxBounds = new Vector2((width - 1) * cellSize - cellSize * 0.5f, (depth - 1) * cellSize - cellSize * 0.5f);

        for (int i = 0; i < count && i < ghostSpawnCells.Count; i++)
        {
            Vector2Int cell = ghostSpawnCells[i];
            Vector3 basePos = MazeGrid.CellToWorld(cell.x, cell.y);
            Vector3 spawnPos = new Vector3(basePos.x, GhostRestY, basePos.z);

            GameObject g = Instantiate(phantomGhostPrefab, spawnPos, Quaternion.identity, ghostsRoot.transform);
            g.name = "PhantomGhost_" + i;

            PhantomGhost pg = g.GetComponent<PhantomGhost>();
            pg.minBounds = minBounds;
            pg.maxBounds = maxBounds;
        }
    }

    // Always destroys and recreates rather than reusing a found instance — mirrors RemoveExistingPlayer.
    // A GameManager left over in the scene (e.g. from a previous "Generate Maze Now" run) has no
    // guaranteed Awake() order relative to this LevelBuilder, so reusing it could leave
    // GameManager.Instance null right when the totalPellets assignment below needs it. Creating fresh
    // here calls Awake() synchronously (AddComponent guarantees this), so Instance is always ready.
    void EnsureGameManager()
    {
        GameManager existing = FindObjectOfType<GameManager>();
        if (existing != null) DestroyImmediate(existing.gameObject);

        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.stage = startingStage; // keep berserk/final-stage checks in sync with BuildStage()'s currentStage
        gm.sfxSource = gmObj.AddComponent<AudioSource>();
        gm.sfxSource.playOnAwake = false;
        gm.stageClearClip = stageClearClip;
        gm.stageClearNextClip = stageClearNextClip;
        gm.playerDeathClip = playerDeathClip;
        gm.restartClip = restartClip;
        gm.mainMenuButtonClip = mainMenuButtonClip;

        gm.auraSource = gmObj.AddComponent<AudioSource>();
        gm.auraSource.playOnAwake = false;
        gm.powerAuraClip = powerAuraClip;
    }

    void MarkDirty()
    {
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }
}
