using UnityEngine;

// Builds the ending-scene diorama: a dark platform with the three dancing Pac-Man models cycling
// on top of it. Mirrors MainMenuBackground's pattern deliberately (autoGenerate flag + a
// [ContextMenu] editor-preview button) - that project's lesson was that iterating on a decorative
// scene entirely through Play-mode round-trips is slow, so this one starts with the "just look at
// it and adjust the camera/lighting directly in the editor" workflow already built in.
public class EndingSceneSetup : MonoBehaviour
{
    // Off by default once a layout has been hand-tuned and is meant to stick - same convention as
    // MainMenuBackground.autoGenerate.
    public bool autoGenerate = true;

    [Header("Dancing Pac-Man (assign the 3 usdz dance models, in the order they should play)")]
    public GameObject[] dancePacmanModels = new GameObject[3];
    // The usdz assets themselves carry no Animator - dragging one into the Scene view by hand
    // triggers some VARCO-bridge editor-only wiring that attaches it together with the matching
    // "..._Controller.controller" sitting next to it in the same import folder, but
    // GameObject.Instantiate() from a script does not get that for free. Assign each dance
    // model's own "<name>_Controller.controller" here, in the same order as dancePacmanModels,
    // so SpawnDancer() can attach the Animator itself.
    public RuntimeAnimatorController[] danceControllers = new RuntimeAnimatorController[3];
    public float pacmanScale = 1f;
    public float pacmanGroundY;
    // Measured: all three dance models' SkinnedMeshRenderer bounds sit ~0.08 below their own
    // pivot, so without this their feet sink slightly into the platform instead of standing on it.
    public float footClearance = 0.085f;

    [Header("Platform")]
    public float platformRadius = 2.2f;
    public float platformHeight = 0.5f;
    public Color platformColor = new Color(0.12f, 0.12f, 0.16f);
    public Color platformEmissionColor = new Color(0.05f, 0.5f, 0.6f);
    // Reuses the same VarcoNeon set LevelBuilder applies to the maze floor - null keeps the
    // platform on its flat platformColor/platformEmissionColor instead.
    public Texture2D floorTexture;
    public float floorEmissionStrength = 2.5f;
    public float floorTileRepeats = 3f;

    [Header("Background Wall (optional neon backdrop behind the dancer)")]
    public Texture2D backgroundWallTexture;
    public float wallEmissionStrength = 2.5f;
    // Placed beyond FireworksSpawner's areaMax.z (18) so the fireworks burst in the open space
    // between the dancer and the wall instead of behind it where the wall would hide them: sized
    // large enough at that distance to fill the camera frustum edge-to-edge with no black margin.
    public float wallDistance = 20f;
    public float wallWidth = 60f;
    public float wallHeight = 30f;
    public float wallTileRepeatsX = 16f;
    public float wallTileRepeatsY = 9f;

    [Header("Lighting (dark background, subject lit from the front/below for the low-angle shot)")]
    public Color ambientColor = new Color(0.03f, 0.03f, 0.05f);
    public Color spotLightColor = new Color(1f, 0.95f, 0.85f);
    public float spotLightIntensity = 8f;

    GameObject dancerRoot;

    void Awake()
    {
        if (!autoGenerate) return;
        Generate();
    }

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
        BuildPlatform();
        BuildBackgroundWall();
        SpawnDancer();
        ApplyLighting();
    }

    void ClearGenerated()
    {
        string[] names = { "Platform", "Dancer", "BackgroundWall" };
        foreach (string n in names)
        {
            Transform t = transform.Find(n);
            if (t != null) DestroyImmediate(t.gameObject);
        }
    }

    void BuildPlatform()
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(lit);
        mat.color = platformColor;
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetColor("_EmissionColor", platformEmissionColor);
        ApplyNeonTexture(mat, floorTexture, floorEmissionStrength);
        if (floorTexture != null) mat.SetTextureScale("_BaseMap", new Vector2(floorTileRepeats, floorTileRepeats));

        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        platform.name = "Platform";
        platform.transform.SetParent(transform);
        platform.transform.localPosition = new Vector3(0f, -platformHeight / 2f, 0f);
        // Unity's default Cylinder mesh is 2 units tall and 1 unit radius at scale (1,1,1).
        platform.transform.localScale = new Vector3(platformRadius * 2f, platformHeight / 2f, platformRadius * 2f);
        platform.GetComponent<Renderer>().sharedMaterial = mat;

        pacmanGroundY = 0f;
    }

    void BuildBackgroundWall()
    {
        if (backgroundWallTexture == null) return;

        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(lit);
        mat.color = Color.white;
        ApplyNeonTexture(mat, backgroundWallTexture, wallEmissionStrength);
        mat.SetTextureScale("_BaseMap", new Vector2(wallTileRepeatsX, wallTileRepeatsY));
        mat.SetTextureScale("_EmissionMap", new Vector2(wallTileRepeatsX, wallTileRepeatsY));

        // Unity's default Quad mesh normal faces -Z, which is exactly the direction the Main
        // Camera sits in relative to this wall (camera at -Z, wall further along +Z) - no extra
        // spin needed for the textured face to be the one the camera sees.
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
        wall.name = "BackgroundWall";
        wall.transform.SetParent(transform);
        wall.transform.localPosition = new Vector3(0f, wallHeight / 2f, wallDistance);
        wall.transform.localScale = new Vector3(wallWidth, wallHeight, 1f);
        wall.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // Wires a texture as both base color and emission source, so the neon lines baked into the
    // texture glow (feeding Bloom) while the dark background pixels stay dark - a flat emission
    // color would wash out the whole surface instead of just the lines. Mirrors
    // LevelBuilder.ApplyNeonTexture(). No-op if texture is null.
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

    void SpawnDancer()
    {
        dancerRoot = new GameObject("Dancer");
        dancerRoot.transform.SetParent(transform);
        dancerRoot.transform.localPosition = new Vector3(0f, pacmanGroundY + footClearance, 0f);

        GameObject[] instances = new GameObject[dancePacmanModels.Length];
        for (int i = 0; i < dancePacmanModels.Length; i++)
        {
            if (dancePacmanModels[i] == null) continue;
            GameObject inst = Instantiate(dancePacmanModels[i], dancerRoot.transform);
            inst.name = "Dance_" + i;
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one * pacmanScale;

            Animator anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            if (i < danceControllers.Length && danceControllers[i] != null)
                anim.runtimeAnimatorController = danceControllers[i];

            instances[i] = inst;
        }

        DancingPacmanCycle cycle = dancerRoot.AddComponent<DancingPacmanCycle>();
        cycle.danceModels = instances;
        // AddComponent() already ran OnEnable() above, before danceModels was assigned - Init()
        // here is what actually puts the cycle into its correct starting state.
        cycle.Init();
    }

    void ApplyLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColor;
        RenderSettings.fog = false;
    }
}
