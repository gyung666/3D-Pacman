using UnityEngine;
using UnityEngine.UI;

// Lays out a string as an arc of individual per-character UI Text objects (Unity's legacy Text
// has no built-in text-on-a-curve, and this project has no TextMeshPro installed - see
// MainMenuUI/Title for the same constraint), each with a cyan + magenta drop-shadow offset in
// opposite directions to fake the chromatic-aberration "glitch" look of the reference 3D-pixel
// font instead of an actual pixel font asset the project doesn't have.
public class ArcText : MonoBehaviour
{
    // Off by default once the arc has been hand-positioned and is meant to stick - same
    // convention as EndingSceneSetup/MainMenuBackground.autoGenerate. Without this, every Play
    // (Awake runs unconditionally) tears down and rebuilds every character from radius/arcDegrees
    // alone, silently discarding any manual per-character or parent-transform tweak made in the
    // editor that isn't reflected in those fields.
    public bool autoGenerate = true;

    public string text = "CONGRATULATION!!";
    public float radius = 260f;
    // Total angular spread the string is bent across, centered on straight up (90 deg).
    public float arcDegrees = 110f;
    public int fontSize = 64;
    public Color baseColor = Color.black;
    public Color glitchColorA = new Color(0f, 0.95f, 1f);
    public Color glitchColorB = new Color(1f, 0f, 0.65f);
    public Vector2 glitchOffset = new Vector2(4f, 4f);
    public FontStyle fontStyle = FontStyle.Bold;

    void Awake()
    {
        if (!autoGenerate) return;
        Build();
    }

    [ContextMenu("Rebuild Arc Text")]
    public void BuildInEditor()
    {
        Build();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        int n = text.Length;
        if (n == 0) return;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        // Single-character spread, evenly spaced across the arc - n==1 has no meaningful spread.
        float step = n > 1 ? arcDegrees / (n - 1) : 0f;
        float startAngle = 90f + arcDegrees / 2f;

        for (int i = 0; i < n; i++)
        {
            float angleDeg = startAngle - step * i;
            float rad = angleDeg * Mathf.Deg2Rad;
            Vector2 pos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;

            GameObject go = new GameObject("Char_" + i + "_" + text[i]);
            go.transform.SetParent(transform, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(fontSize * 1.3f, fontSize * 1.4f);
            rt.anchoredPosition = pos;
            // Each glyph's local "up" points radially outward from the arc's center, so the whole
            // string reads as if wrapped around a circle rather than just floating on one.
            rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg - 90f);

            Text t = go.AddComponent<Text>();
            t.text = text[i].ToString();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = fontStyle;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = baseColor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            Shadow shadowA = go.AddComponent<Shadow>();
            shadowA.effectColor = glitchColorA;
            shadowA.effectDistance = glitchOffset;

            Shadow shadowB = go.AddComponent<Shadow>();
            shadowB.effectColor = glitchColorB;
            shadowB.effectDistance = -glitchOffset;
        }
    }
}
