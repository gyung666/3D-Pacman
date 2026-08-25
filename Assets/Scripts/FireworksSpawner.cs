using UnityEngine;

// Procedurally spawns one-shot firework bursts (radial particle explosion + a fading trail color)
// at random points in a box behind/above the subject, on a random timer - no particle asset
// needed, everything is built from a ParticleSystem configured entirely in code, matching how the
// rest of this project's decorative scenes (menu hallway, neon textures) are built procedurally
// rather than from imported art.
public class FireworksSpawner : MonoBehaviour
{
    public float minInterval = 0.6f;
    public float maxInterval = 1.8f;
    public Vector3 areaMin = new Vector3(-9f, 5f, 8f);
    public Vector3 areaMax = new Vector3(9f, 13f, 18f);
    public Color[] palette = new Color[]
    {
        new Color(1f, 0.25f, 0.25f),
        new Color(1f, 0.85f, 0.2f),
        new Color(0.3f, 0.9f, 1f),
        new Color(1f, 0.3f, 0.9f),
        new Color(0.4f, 1f, 0.4f),
        new Color(1f, 0.55f, 0.15f),
    };
    public int particlesPerBurst = 70;
    public float burstLifetime = 1.3f;

    float timer;
    Material sharedParticleMaterial;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            SpawnBurst();
            timer = Random.Range(minInterval, maxInterval);
        }
    }

    void SpawnBurst()
    {
        Vector3 pos = new Vector3(
            Random.Range(areaMin.x, areaMax.x),
            Random.Range(areaMin.y, areaMax.y),
            Random.Range(areaMin.z, areaMax.z));

        GameObject go = new GameObject("FireworkBurst");
        go.transform.SetParent(transform);
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        // AddComponent() starts it immediately (playOnAwake defaults true), and changing
        // main.duration on an already-playing system logs a warning - stop it first, configure
        // everything, then start it explicitly once below.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Color c = palette[Random.Range(0, palette.Length)];

        var main = ps.main;
        main.loop = false;
        main.duration = burstLifetime;
        main.startLifetime = burstLifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = c;
        main.gravityModifier = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)particlesPerBurst) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c, 0.25f), new GradientColorKey(c, 0.7f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        colorOverLifetime.color = grad;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
        if (sharedParticleMaterial == null)
        {
            // "Particles/Standard Unlit" ships with URP and reads _BaseColor per-particle without
            // needing a texture, which is enough for a bright glowing dot.
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            sharedParticleMaterial = new Material(shader);
        }
        psRenderer.material = sharedParticleMaterial;

        ps.Play();
        Destroy(go, burstLifetime + 0.5f);
    }
}
